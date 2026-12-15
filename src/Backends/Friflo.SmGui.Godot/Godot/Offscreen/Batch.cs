// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Numerics;
using System.Runtime.InteropServices;
using Godot;
using Godot.Collections;
using Vector2   = System.Numerics.Vector2;
using Generic   = System.Collections.Generic;

// ReSharper disable RedundantArgumentDefaultValue
// ReSharper disable ReplaceSliceWithRangeIndexer
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


public sealed class GodotOffscreenBatch : SmBatch
{
    private readonly    RenderingDevice rd;
    private readonly    Rid             shaderRid;
    private readonly    Rid             pipelineRid;

    private readonly    Rid             linearSampler;
    private readonly    Rid             nearestSampler;
    private             Rid             fallbackTexture;
    private             Rid             fallbackUniformSet;
    private readonly    Generic.Dictionary<(Rid TextureRid, Rid SamplerRid), Rid> uniformSetCache = new();

    private             Rid             colorTexture;
    private             Rid             framebuffer;
    private             int             targetWidth;
    private             int             targetHeight;

    internal GodotOffscreenBatch(GodotOffscreenGuiBackend backend, int maxVertices)
        : base(default, backend, maxVertices, null)
    {
        rd              = backend.rd;
        shaderRid       = backend.shaderRid;
        linearSampler   = backend.linearSampler;
        nearestSampler  = backend.nearestSampler;
        fallbackTexture = CreateFallbackTexture(rd);
        if (fallbackTexture.IsValid) {
            fallbackUniformSet = CreateTextureUniformSet(rd, shaderRid, fallbackTexture, linearSampler);
        }
        pipelineRid = backend.pipelineRid;
    }

    protected override void InitBatch() { }

    public Rid TextureRid => colorTexture;
    
    private static readonly Matrix4x4 FlipYMatrix = Matrix4x4.CreateScale(1f, -1f, 1f);

    public void DrawCommandList(int viewportWidth, int viewportHeight)
    {
        EndBatch();

        if (DrawList.Length == 0 || viewportWidth <= 0 || viewportHeight <= 0) {
            return;
        }

        if (!EnsureOffscreenTarget(viewportWidth, viewportHeight)) {
            return;
        }

        var vertexBuffer = (GodotOffscreenBuffer<Vertex2D>)gpuVertexBuffer;
        var indexBuffer  = (GodotOffscreenBuffer<uint>)gpuIndexBuffer;

        var drawList = rd.DrawListBegin(framebuffer, RenderingDevice.DrawFlags.DefaultAll);
        if (drawList < 0) {
            return;
        }

        rd.DrawListBindRenderPipeline(drawList, pipelineRid);
        rd.DrawListBindVertexArray(drawList, vertexBuffer.arrayRid);
        rd.DrawListBindIndexArray (drawList, indexBuffer.arrayRid);

        var scissor = new RectVector2(Vector2.Zero, new Vector2(viewportWidth, viewportHeight));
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

            // Flip Y axis in projection matrix
            var flipped         = cmd.projection * FlipYMatrix;
            var pushConstants   = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref flipped, 1));

            rd.DrawListSetPushConstant(drawList, pushConstants, (uint)pushConstants.Length);

            rd.DrawListDraw(drawList, true, 1, 0);
        }

        rd.DrawListDisableScissor(drawList);
        rd.DrawListEnd();
    }

    private Rid GetOrCreateCommandUniformSet(in DrawCommand cmd)
    {
        var texRid = fallbackTexture;
        var offscreenTex = (GodotOffscreenTexture)cmd.texture.native;
        if (!offscreenTex.IsDisposed && offscreenTex.TextureRid.IsValid) {
            texRid = offscreenTex.TextureRid;
        }

        var samplerRid = cmd.samplerFilter == SamplerFilter.Nearest ? nearestSampler : linearSampler;
        if (!texRid.IsValid) {
            return fallbackUniformSet;
        }

        if (texRid == fallbackTexture && samplerRid == linearSampler && fallbackUniformSet.IsValid) {
            return fallbackUniformSet;
        }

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

    private static Rid CreateFallbackTexture(RenderingDevice device)
    {
        var format = new RDTextureFormat {
            Width       = 1,
            Height      = 1,
            Format      = RenderingDevice.DataFormat.R8G8B8A8Unorm,
            TextureType = RenderingDevice.TextureType.Type2D,
            Samples     = RenderingDevice.TextureSamples.Samples1,
            UsageBits   = RenderingDevice.TextureUsageBits.SamplingBit
        };
        var whitePixel = new byte[] { 255, 255, 255, 255 };
        return device.TextureCreate(format, new RDTextureView(), new Array<byte[]> { whitePixel });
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

        return true;
    }

    private void FreeOffscreenTarget()
    {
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
        foreach (var cachedRid in uniformSetCache.Values) {
            if (cachedRid.IsValid) {
                rd.FreeRid(cachedRid);
            }
        }
        uniformSetCache.Clear();

        if (fallbackUniformSet.IsValid) {
            rd.FreeRid(fallbackUniformSet);
            fallbackUniformSet = default;
        }
        if (fallbackTexture.IsValid) {
            rd.FreeRid(fallbackTexture);
            fallbackTexture = default;
        }
        FreeOffscreenTarget();
        
        base.Dispose();
    }
}