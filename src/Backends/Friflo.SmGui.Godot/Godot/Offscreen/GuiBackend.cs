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
    internal readonly   Rid             pipelineRid;
    private             bool            isDisposed;
    internal            Rid             linearSampler;
    internal            Rid             nearestSampler;

    public GodotOffscreenGuiBackend(IGuiAssets assets) : base(assets)
    {
        rd                      = RenderingServer.GetRenderingDevice();
        vertexFormat            = GodotOffscreenPipeline.CreateVertexFormat(rd);
        var framebufferFormat   = GodotOffscreenPipeline.CreateFramebufferFormat(rd);
        shaderRid               = GodotOffscreenPipeline.CreateShaderProgram(rd);
        pipelineRid             = GodotOffscreenPipeline.CreatePipeline(rd, shaderRid, framebufferFormat, vertexFormat);
        
        linearSampler           = GodotOffscreenPipeline.CreateSampler(rd, RenderingDevice.SamplerFilter.Linear);
        nearestSampler          = GodotOffscreenPipeline.CreateSampler(rd, RenderingDevice.SamplerFilter.Nearest);
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        
        if (linearSampler.IsValid) {
            rd.FreeRid(linearSampler);
            linearSampler = default;
        }
        if (nearestSampler.IsValid) {
            rd.FreeRid(nearestSampler);
            nearestSampler = default;
        }
        if (pipelineRid.IsValid) {
            rd.FreeRid(pipelineRid);
        }
        if (shaderRid.IsValid) {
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
        if (width > 0 && height > 0) {
            var format = new RDTextureFormat {
                Width       = (uint)width,
                Height      = (uint)height,
                Format      = RenderingDevice.DataFormat.R8G8B8A8Unorm,
                TextureType = RenderingDevice.TextureType.Type2D,
                Samples     = RenderingDevice.TextureSamples.Samples1,
                UsageBits   = RenderingDevice.TextureUsageBits.SamplingBit |
                              RenderingDevice.TextureUsageBits.CanCopyToBit
            };

            texRid = rgbaPixels.Length > 0
                ? rd.TextureCreate(format, new RDTextureView(), new global::Godot.Collections.Array<byte[]> { rgbaPixels })
                : rd.TextureCreate(format, new RDTextureView());
        }

        var native = new GodotOffscreenTexture(rd, texRid, rgbaPixels, width, height, name);
        return native.AsSmTexture();
    }

    protected override SmBuffer<Vertex2D> CreateVertexBuffer(int vertexCount)
    {
        return new GodotOffscreenBuffer<Vertex2D>(this, vertexCount, true);
    }

    protected override SmBuffer<uint> CreateIndexBuffer(int indexCount)
    {
        return new GodotOffscreenBuffer<uint>(this, indexCount, false);
    }

    public override SmTexture LoadTexture(Stream stream, string name, SmTextureUsage usage = SmTextureUsage.TextureBinding | SmTextureUsage.CopyDst)
    {
        var image = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);
        return CreateTexture(name, image.width, image.height, image.data);
    }
}