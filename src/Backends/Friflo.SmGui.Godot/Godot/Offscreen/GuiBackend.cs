// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.IO;
using System.Runtime.CompilerServices;
using Godot;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Godot;


public sealed class GodotOffscreenGuiBackend : SmGuiBackend
{
    public   readonly   RenderingDevice rd;
    internal readonly   Rid             shaderRid;
    internal readonly   long            vertexFormat;
    internal readonly   long            framebufferFormat;
    private             bool            isDisposed;

    public GodotOffscreenGuiBackend(IGuiAssets assets) : base(assets)
    {
        rd = RenderingServer.GetRenderingDevice();
        vertexFormat = CreateVertexFormat(rd);
        framebufferFormat = CreateFramebufferFormat(rd);
        shaderRid = CreateShaderProgram(rd);
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        if (rd != null && shaderRid.IsValid) {
            rd.FreeRid(shaderRid);
        }
        base.Dispose();
    }

    public GodotOffscreenBatch CreateBatch(int maxVertices = 60_000)
    {
        var batch = new GodotOffscreenBatch(this, maxVertices) { UiType = UiType.NativeGui };
        InitBatch(batch);
        return batch;
    }

    public override SmTexture CreateTexture(string name, int width, int height, byte[] rgbaPixels)
    {
        Rid texRid = default;
        if (rd != null && width > 0 && height > 0) {
            var format = new RDTextureFormat {
                Width = (uint)width,
                Height = (uint)height,
                Format = RenderingDevice.DataFormat.R8G8B8A8Unorm,
                TextureType = RenderingDevice.TextureType.Type2D,
                Samples = RenderingDevice.TextureSamples.Samples1,
                UsageBits = RenderingDevice.TextureUsageBits.SamplingBit |
                            RenderingDevice.TextureUsageBits.CanCopyToBit
            };

            texRid = rgbaPixels != null && rgbaPixels.Length > 0
                ? rd.TextureCreate(format, new RDTextureView(), new global::Godot.Collections.Array<byte[]> { rgbaPixels })
                : rd.TextureCreate(format, new RDTextureView());
        }

        var native = new GodotOffscreenTexture(rd, texRid, rgbaPixels, width, height, name);
        return native.AsSmTexture();
    }

    private static long CreateVertexFormat(RenderingDevice device)
    {
        if (device == null) {
            return -1;
        }

        // Vertex2D layout: position (vec2), uv (vec2), color (uint32 RGBA8) on binding 0.
        var stride = (uint)Unsafe.SizeOf<Vertex2D>();
        var attrs = new global::Godot.Collections.Array<RDVertexAttribute> {
            new() {
                Location = 0,
                Binding = 0,
                Format = RenderingDevice.DataFormat.R32G32Sfloat,
                Offset = 0,
                Stride = stride
            },
            new() {
                Location = 1,
                Binding = 0,
                Format = RenderingDevice.DataFormat.R32G32Sfloat,
                Offset = 8,
                Stride = stride
            },
            new() {
                Location = 2,
                Binding = 0,
                Format = RenderingDevice.DataFormat.R32Uint,
                Offset = 16,
                Stride = stride
            }
        };
        return device.VertexFormatCreate(attrs);
    }

    private static long CreateFramebufferFormat(RenderingDevice device)
    {
        if (device == null) {
            return -1;
        }

        var colorFormat = new RDAttachmentFormat {
            Format = RenderingDevice.DataFormat.R8G8B8A8Unorm,
            Samples = RenderingDevice.TextureSamples.Samples1,
            UsageFlags = (uint)(RenderingDevice.TextureUsageBits.ColorAttachmentBit | RenderingDevice.TextureUsageBits.SamplingBit)
        };
        return device.FramebufferFormatCreate(
            new global::Godot.Collections.Array<RDAttachmentFormat> { colorFormat });
    }

    private static Rid CreateShaderProgram(RenderingDevice device)
    {
        if (device == null) {
            return default;
        }

        var source = new RDShaderSource {
            SourceVertex = @"
#version 450
layout(location = 0) in vec2 in_pos;
layout(location = 1) in vec2 in_uv;
layout(location = 2) in uint in_color;
layout(push_constant, std430) uniform PushConstants {
    mat4 projection;
} pc;
layout(location = 0) out vec2 frag_uv;
layout(location = 1) out vec4 frag_color;
void main() {
    frag_uv = in_uv;
    frag_color = vec4(
        float(in_color & 0xffu) / 255.0,
        float((in_color >> 8u) & 0xffu) / 255.0,
        float((in_color >> 16u) & 0xffu) / 255.0,
        float((in_color >> 24u) & 0xffu) / 255.0
    );
    gl_Position = pc.projection * vec4(in_pos, 0.0, 1.0);
}",
            SourceFragment = @"
#version 450
layout(set = 0, binding = 0) uniform sampler2D uTexture;
layout(location = 0) in vec2 frag_uv;
layout(location = 1) in vec4 frag_color;
layout(location = 0) out vec4 out_color;
void main() {
    out_color = texture(uTexture, frag_uv) * frag_color;
}"
        };

        var spirv = device.ShaderCompileSpirVFromSource(source);
        if (spirv.CompileErrorVertex != "" || spirv.CompileErrorFragment != "") {
            return default;
        }
        return device.ShaderCreateFromSpirV(spirv);
    }

    protected override SmBuffer<Vertex2D> CreateVertexBuffer(int vertexCount)
    {
        var array = new Vertex2D[vertexCount];
        var byteSize = (uint)(array.Length * Unsafe.SizeOf<Vertex2D>());
        var handle = rd != null && byteSize > 0
            ? rd.VertexBufferCreate(byteSize, new byte[byteSize])
            : default;
        return new GodotOffscreenBuffer<Vertex2D>(rd, handle, array, false);
    }

    protected override SmBuffer<uint> CreateIndexBuffer(int indexCount)
    {
        var array = new uint[indexCount];
        var byteSize = (uint)(array.Length * sizeof(uint));
        var handle = rd != null && byteSize > 0
            ? rd.IndexBufferCreate((uint)array.Length, RenderingDevice.IndexBufferFormat.Uint32, new byte[byteSize])
            : default;
        return new GodotOffscreenBuffer<uint>(rd, handle, array, true);
    }

    public override SmTexture LoadTexture(Stream stream, string name, SmTextureUsage usage = SmTextureUsage.TextureBinding | SmTextureUsage.CopyDst)
    {
        var image = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);
        return CreateTexture(name, image.width, image.height, image.data);
    }
}