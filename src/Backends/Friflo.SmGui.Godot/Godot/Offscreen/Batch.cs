// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Runtime.InteropServices;
using Godot;

// ReSharper disable ReplaceSliceWithRangeIndexer
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


public sealed class GodotOffscreenBatch : SmBatch
{
    private readonly    RenderingDevice rd;
    private readonly    Rid             shaderRid;
    private readonly    Rid             pipelineRid;
    private readonly    long            vertexFormat;
    private readonly    long            framebufferFormat;

    private             Rid             linearSampler;
    private             Rid             nearestSampler;
    private             Rid             fallbackTexture;
    private             Rid             fallbackUniformSet;

    private             Rid             colorTexture;
    private             Rid             framebuffer;
    private             int             targetWidth;
    private             int             targetHeight;

    private             Rid             vertexArray;
    private             Rid             indexArray;
    private             Rid             boundVbo;
    private             Rid             boundEbo;
    private             int             boundVertexCount;
    private             int             boundIndexCount;

    internal GodotOffscreenBatch(GodotOffscreenGuiBackend backend, int maxVertices)
        : base(default, backend, maxVertices, null)
    {
        rd                = backend.rd;
        shaderRid         = backend.shaderRid;
        vertexFormat      = backend.vertexFormat;
        framebufferFormat = backend.framebufferFormat;

        if (rd != null) {
            linearSampler  = CreateSampler(rd, RenderingDevice.SamplerFilter.Linear);
            nearestSampler = CreateSampler(rd, RenderingDevice.SamplerFilter.Nearest);
            fallbackTexture = CreateFallbackTexture(rd);
            if (shaderRid.IsValid && fallbackTexture.IsValid && linearSampler.IsValid) {
                fallbackUniformSet = CreateTextureUniformSet(rd, shaderRid, fallbackTexture, linearSampler);
            }
        }

        pipelineRid = CreatePipeline(rd, shaderRid, framebufferFormat, vertexFormat);
    }

    protected override void InitBatch() { }

    public Rid TextureRid => colorTexture;

    public void DrawCommandList(int viewportWidth, int viewportHeight)
    {
        EndBatch();

        if (rd == null || DrawList.Length == 0 || viewportWidth <= 0 || viewportHeight <= 0 || !pipelineRid.IsValid) {
            return;
        }

        if (!EnsureOffscreenTarget(viewportWidth, viewportHeight)) {
            return;
        }

        var vbo = (GodotOffscreenBuffer<Vertex2D>)gpuVertexBuffer;
        var ebo = (GodotOffscreenBuffer<uint>)gpuIndexBuffer;

        EnsureVertexArray(vbo);
        EnsureIndexArray(ebo);

        if (!vertexArray.IsValid || !indexArray.IsValid) {
            return;
        }

        var drawList = rd.DrawListBegin(framebuffer, (RenderingDevice.DrawFlags)0);
        if (drawList < 0) {
            return;
        }

        rd.DrawListBindRenderPipeline(drawList, pipelineRid);
        rd.DrawListBindVertexArray(drawList, vertexArray);
        rd.DrawListBindIndexArray(drawList, indexArray);

        var scissor = new RectVector2(System.Numerics.Vector2.Zero, new System.Numerics.Vector2(viewportWidth, viewportHeight));
        rd.DrawListEnableScissor(drawList, new Rect2(0, 0, viewportWidth, viewportHeight));

        foreach (var cmd in DrawList)
        {
            if (!cmd.scissor.Equals(scissor)) {
                scissor = cmd.scissor;
                rd.DrawListEnableScissor(
                    drawList,
                    new Rect2(scissor.pos.X, scissor.pos.Y, scissor.size.X, scissor.size.Y));
            }

            var uniformSet = GetOrCreateCommandUniformSet(cmd);
            if (uniformSet.IsValid) {
                rd.DrawListBindUniformSet(drawList, uniformSet, 0);
            }

            var pushConstants = BuildPushConstants(cmd.projection, viewportWidth, viewportHeight);
            rd.DrawListSetPushConstant(drawList, pushConstants, (uint)pushConstants.Length);

            rd.DrawListDraw(drawList, true, 1, 0);
        }

        rd.DrawListDisableScissor(drawList);
        rd.DrawListEnd();
    }

    private Rid GetOrCreateCommandUniformSet(in DrawCommand cmd)
    {
        var texRid = fallbackTexture;
        if (cmd.texture.native is GodotOffscreenTexture offscreenTex && !offscreenTex.IsDisposed && offscreenTex.TextureRid.IsValid) {
            texRid = offscreenTex.TextureRid;
        }

        var samplerRid = cmd.samplerFilter == SamplerFilter.Nearest ? nearestSampler : linearSampler;
        if (!texRid.IsValid || !samplerRid.IsValid || !shaderRid.IsValid) {
            return fallbackUniformSet;
        }

        if (texRid == fallbackTexture && samplerRid == linearSampler && fallbackUniformSet.IsValid) {
            return fallbackUniformSet;
        }

        return CreateTextureUniformSet(rd, shaderRid, texRid, samplerRid);
    }

    private static Rid CreateTextureUniformSet(RenderingDevice device, Rid shader, Rid texRid, Rid samplerRid)
    {
        var uniform = new RDUniform {
            UniformType = RenderingDevice.UniformType.SamplerWithTexture,
            Binding = 0
        };
        uniform.AddId(samplerRid);
        uniform.AddId(texRid);

        var uniforms = new global::Godot.Collections.Array<RDUniform> { uniform };
        return device.UniformSetCreate(uniforms, shader, 0);
    }

    private static ReadOnlySpan<byte> BuildPushConstants(in System.Numerics.Matrix4x4 proj, int width, int height)
    {
        // Flip Y by swapping bottom and top in orthographic projection
        var ortho = System.Numerics.Matrix4x4.CreateOrthographicOffCenter(0f, width, 0f, height, -1f, 1f);
        // Column-major 4x4 float matrix (64 bytes) matching GLSL mat4 layout
        float[] floats = {
            ortho.M11, ortho.M12, ortho.M13, ortho.M14,
            ortho.M21, ortho.M22, ortho.M23, ortho.M24,
            ortho.M31, ortho.M32, ortho.M33, ortho.M34,
            ortho.M41, ortho.M42, ortho.M43, ortho.M44
        };
        return MemoryMarshal.AsBytes(floats);
    }

    private static Rid CreateSampler(RenderingDevice device, RenderingDevice.SamplerFilter filter)
    {
        var state = new RDSamplerState {
            MinFilter = filter,
            MagFilter = filter,
            RepeatU = RenderingDevice.SamplerRepeatMode.ClampToEdge,
            RepeatV = RenderingDevice.SamplerRepeatMode.ClampToEdge,
            RepeatW = RenderingDevice.SamplerRepeatMode.ClampToEdge
        };
        return device.SamplerCreate(state);
    }

    private static Rid CreateFallbackTexture(RenderingDevice device)
    {
        var format = new RDTextureFormat {
            Width = 1,
            Height = 1,
            Format = RenderingDevice.DataFormat.R8G8B8A8Unorm,
            TextureType = RenderingDevice.TextureType.Type2D,
            Samples = RenderingDevice.TextureSamples.Samples1,
            UsageBits = RenderingDevice.TextureUsageBits.SamplingBit
        };
        var whitePixel = new byte[] { 255, 255, 255, 255 };
        return device.TextureCreate(format, new RDTextureView(), new global::Godot.Collections.Array<byte[]> { whitePixel });
    }

    private void EnsureVertexArray(GodotOffscreenBuffer<Vertex2D> vbo)
    {
        if (boundVbo == vbo.handle && boundVertexCount == vbo.array.Length && vertexArray.IsValid) {
            return;
        }

        if (vertexArray.IsValid) {
            rd.FreeRid(vertexArray);
            vertexArray = default;
        }

        boundVbo = vbo.handle;
        boundVertexCount = vbo.array.Length;

        if (vbo.handle.IsValid && boundVertexCount > 0) {
            var buffers = new global::Godot.Collections.Array<Rid> { vbo.handle };
            vertexArray = rd.VertexArrayCreate((uint)boundVertexCount, vertexFormat, buffers);
        }
    }

    private void EnsureIndexArray(GodotOffscreenBuffer<uint> ebo)
    {
        if (boundEbo == ebo.handle && boundIndexCount == ebo.array.Length && indexArray.IsValid) {
            return;
        }

        if (indexArray.IsValid) {
            rd.FreeRid(indexArray);
            indexArray = default;
        }

        boundEbo = ebo.handle;
        boundIndexCount = ebo.array.Length;

        if (ebo.handle.IsValid && boundIndexCount > 0) {
            indexArray = rd.IndexArrayCreate(ebo.handle, 0, (uint)boundIndexCount);
        }
    }

    private bool EnsureOffscreenTarget(int width, int height)
    {
        if (framebuffer.IsValid && targetWidth == width && targetHeight == height) {
            return true;
        }

        FreeOffscreenTarget();
        targetWidth = width;
        targetHeight = height;

        var texFormat = new RDTextureFormat {
            Width = (uint)width,
            Height = (uint)height,
            Format = RenderingDevice.DataFormat.R8G8B8A8Unorm,
            TextureType = RenderingDevice.TextureType.Type2D,
            Samples = RenderingDevice.TextureSamples.Samples1,
            UsageBits = RenderingDevice.TextureUsageBits.ColorAttachmentBit |
                        RenderingDevice.TextureUsageBits.SamplingBit |
                        RenderingDevice.TextureUsageBits.CanCopyFromBit |
                        RenderingDevice.TextureUsageBits.CanCopyToBit
        };

        colorTexture = rd.TextureCreate(texFormat, new RDTextureView());
        if (!colorTexture.IsValid) {
            FreeOffscreenTarget();
            return false;
        }

        var attachments = new global::Godot.Collections.Array<Rid> { colorTexture };
        framebuffer = rd.FramebufferCreate(attachments);
        if (!framebuffer.IsValid) {
            FreeOffscreenTarget();
            return false;
        }

        return true;
    }

    private static Rid CreatePipeline(RenderingDevice device, Rid shader, long fbFormat, long vFormat)
    {
        if (device == null || !shader.IsValid || fbFormat < 0 || vFormat < 0) {
            return default;
        }

        var blendAttachment = new RDPipelineColorBlendStateAttachment {
            EnableBlend = true,
            SrcColorBlendFactor = RenderingDevice.BlendFactor.SrcAlpha,
            DstColorBlendFactor = RenderingDevice.BlendFactor.OneMinusSrcAlpha,
            ColorBlendOp = RenderingDevice.BlendOperation.Add,
            SrcAlphaBlendFactor = RenderingDevice.BlendFactor.One,
            DstAlphaBlendFactor = RenderingDevice.BlendFactor.OneMinusSrcAlpha,
            AlphaBlendOp = RenderingDevice.BlendOperation.Add,
            WriteR = true,
            WriteG = true,
            WriteB = true,
            WriteA = true
        };
        var blendState = new RDPipelineColorBlendState {
            Attachments = new global::Godot.Collections.Array<RDPipelineColorBlendStateAttachment> { blendAttachment }
        };

        return device.RenderPipelineCreate(
            shader,
            fbFormat,
            vFormat,
            RenderingDevice.RenderPrimitive.Triangles,
            new RDPipelineRasterizationState(),
            new RDPipelineMultisampleState(),
            new RDPipelineDepthStencilState(),
            blendState,
            0);
    }

    private void FreeOffscreenTarget()
    {
        if (rd == null) {
            return;
        }
        if (framebuffer.IsValid) {
            rd.FreeRid(framebuffer);
            framebuffer = default;
        }
        if (colorTexture.IsValid) {
            rd.FreeRid(colorTexture);
            colorTexture = default;
        }
        targetWidth = 0;
        targetHeight = 0;
    }

    public override void Dispose()
    {
        if (rd == null) {
            return;
        }
        if (vertexArray.IsValid) {
            rd.FreeRid(vertexArray);
            vertexArray = default;
        }
        if (indexArray.IsValid) {
            rd.FreeRid(indexArray);
            indexArray = default;
        }
        if (fallbackUniformSet.IsValid) {
            rd.FreeRid(fallbackUniformSet);
            fallbackUniformSet = default;
        }
        if (fallbackTexture.IsValid) {
            rd.FreeRid(fallbackTexture);
            fallbackTexture = default;
        }
        if (linearSampler.IsValid) {
            rd.FreeRid(linearSampler);
            linearSampler = default;
        }
        if (nearestSampler.IsValid) {
            rd.FreeRid(nearestSampler);
            nearestSampler = default;
        }
        FreeOffscreenTarget();
        if (pipelineRid.IsValid) {
            rd.FreeRid(pipelineRid);
        }
    }
}