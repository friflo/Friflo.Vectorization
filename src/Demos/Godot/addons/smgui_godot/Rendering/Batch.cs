// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Numerics;
using System.Runtime.InteropServices;
using Godot;
using Godot.Collections;
using Vector2   = System.Numerics.Vector2;
using Generic   = System.Collections.Generic;

// ReSharper disable RedundantCast
// ReSharper disable UseNullPropagation
// ReSharper disable ConvertToAutoPropertyWithPrivateSetter
// ReSharper disable RedundantArgumentDefaultValue
// ReSharper disable ReplaceSliceWithRangeIndexer
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


public sealed class GodotBatch : SmBatch
{
    public              Rid             TextureRid      => colorTexture;
    public              Texture2Drd?    OutputTexture   => outputTexture;
    
    private readonly    RenderingDevice rd;
    private readonly    Rid             shaderRid;
    private readonly    Rid[]           pipelines;

    private readonly    Rid             linearSampler;
    private readonly    Rid             nearestSampler;
    private readonly    Generic.Dictionary<(Rid TextureRid, Rid SamplerRid), Rid> uniformSetCache = new();

    private             Rid             colorTexture;
    private             Rid             framebuffer;
    private             Texture2Drd?    outputTexture;
    private             int             targetWidth;
    private             int             targetHeight;

    internal GodotBatch(GodotGuiBackend backend, GuiHost host, int maxVertices)
        : base(default, backend, host, maxVertices, null)
    {
        var pipeline    = backend.pipeline;
        rd              = pipeline.rd;
        shaderRid       = pipeline.shaderRid;
        linearSampler   = pipeline.linearSampler;
        nearestSampler  = pipeline.nearestSampler;
        pipelines       = pipeline.pipelines;
    }

    protected override void InitBatch() { }

    
    private static readonly Matrix4x4 FlipYMatrix = Matrix4x4.CreateScale(1f, -1f, 1f);

    public void DrawCommandList(int viewportWidth, int viewportHeight, in Color clearColor)
    {
        EndBatch();

        if (DrawList.Length == 0 || viewportWidth <= 0 || viewportHeight <= 0) {
            return;
        }

        if (!EnsureOffscreenTarget(viewportWidth, viewportHeight)) {
            return;
        }
        
        rd.TextureClear(colorTexture, clearColor, 0, 1, 0, 1);

        var vertexBuffer = (GodotOffscreenBuffer<Vertex2D>)gpuVertexBuffer;
        var indexBuffer  = (GodotOffscreenBuffer<uint>)gpuIndexBuffer;
        
        // Upload vertices to GPU
        gpuVertexBuffer.Write(0, Vertices.Length);

        var drawList = rd.DrawListBegin(framebuffer, RenderingDevice.DrawFlags.DefaultAll);
        if (drawList < 0) {
            return;
        }
        var currentBlendState = (BlendState)(int)-1;
        rd.DrawListBindVertexArray(drawList, vertexBuffer.arrayRid);

        var scissor = new RectVector2(Vector2.Zero, new Vector2(viewportWidth, viewportHeight));
        rd.DrawListEnableScissor(drawList, new Rect2(0, 0, viewportWidth, viewportHeight));

        foreach (var cmd in DrawList)
        {
            if (cmd.indexView.length <= 0) {
                continue;
            }
            if (!cmd.scissor.Equals(scissor)) {
                scissor = cmd.scissor;
                rd.DrawListEnableScissor(drawList, new Rect2(scissor.pos.X, scissor.pos.Y, scissor.size.X, scissor.size.Y));
            }
            if (currentBlendState != cmd.blendState) {
                currentBlendState = cmd.blendState;
                rd.DrawListBindRenderPipeline(drawList, pipelines[(int)currentBlendState]);
            }
            var indexOffset     = cmd.vertexView.offset / 4 * 6;
            var indexArrayRid   = rd.IndexArrayCreate(indexBuffer.bufferRid, (uint)indexOffset, (uint)cmd.indexView.length);
            if (!indexArrayRid.IsValid) {
                continue;
            }
            rd.DrawListBindIndexArray(drawList, indexArrayRid);

            var uniformSet = GetOrCreateCommandUniformSet(cmd);
            if (uniformSet.IsValid) {
                rd.DrawListBindUniformSet(drawList, uniformSet, 0);
            }
            // Flip Y axis in projection matrix
            var flipped         = cmd.projection * FlipYMatrix;
            var pushConstants   = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref flipped, 1));

            rd.DrawListSetPushConstant(drawList, pushConstants, (uint)pushConstants.Length);

            rd.DrawListDraw(drawList, true, 1, 0);
            rd.FreeRid(indexArrayRid);
        }

        rd.DrawListDisableScissor(drawList);
        rd.DrawListEnd();
    }

    private Rid GetOrCreateCommandUniformSet(in DrawCommand cmd)
    {
        var offscreenTex = (GodotOffscreenTexture)cmd.texture.native;
        if (offscreenTex.IsDisposed || !offscreenTex.TextureRid.IsValid) {
            return default;
        }

        var texRid     = offscreenTex.TextureRid;
        var samplerRid = cmd.samplerFilter == SamplerFilter.Nearest ? nearestSampler : linearSampler;

        var key = (texRid, samplerRid);
        if (uniformSetCache.TryGetValue(key, out var cached) && cached.IsValid) {
            return cached;
        }

        var created = CreateTextureUniformSet(rd, shaderRid, texRid, samplerRid);
        if (created.IsValid) {
            uniformSetCache[key] = created;
        }
        return created;
    }

    private static Rid CreateTextureUniformSet(RenderingDevice device, Rid shader, Rid texRid, Rid samplerRid)
    {
        var uniform = new RDUniform {
            UniformType = RenderingDevice.UniformType.SamplerWithTexture,
            Binding = 0
        };
        uniform.AddId(samplerRid);
        uniform.AddId(texRid);

        var uniforms = new Array<RDUniform> { uniform };
        return device.UniformSetCreate(uniforms, shader, 0);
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
            Width       = (uint)width,
            Height      = (uint)height,
            Format      = RenderingDevice.DataFormat.R8G8B8A8Unorm,
            TextureType = RenderingDevice.TextureType.Type2D,
            Samples     = RenderingDevice.TextureSamples.Samples1,
            UsageBits   = RenderingDevice.TextureUsageBits.ColorAttachmentBit |
                          RenderingDevice.TextureUsageBits.SamplingBit |
                          RenderingDevice.TextureUsageBits.CanCopyFromBit |
                          RenderingDevice.TextureUsageBits.CanCopyToBit
        };

        colorTexture = rd.TextureCreate(texFormat, new RDTextureView());
        if (!colorTexture.IsValid) {
            FreeOffscreenTarget();
            return false;
        }

        var attachments = new Array<Rid> { colorTexture };
        framebuffer = rd.FramebufferCreate(attachments);
        if (!framebuffer.IsValid) {
            FreeOffscreenTarget();
            return false;
        }

        outputTexture ??= new Texture2Drd();
        outputTexture.TextureRdRid = colorTexture;

        return true;
    }

    private void FreeOffscreenTarget()
    {
        if (outputTexture != null) {
            outputTexture.TextureRdRid = default;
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

    protected override void Shutdown()
    {
        /* foreach (var cachedRid in uniformSetCache.Values) {
            if (cachedRid.IsValid) {
                rd.FreeRid(cachedRid);
            }
        } */
        uniformSetCache.Clear();

        FreeOffscreenTarget();
        outputTexture?.Dispose();
        outputTexture = null;
        
        base.Shutdown();
    }
}