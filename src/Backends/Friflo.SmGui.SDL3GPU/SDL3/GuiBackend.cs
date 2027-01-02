// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.IO;
using SDL3;

// ReSharper disable HeuristicUnreachableCode
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Global
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.SDL3GPU;

public sealed class Sdl3GpuBackend : SmGuiBackend
{
    private  readonly   IntPtr      device;
    internal readonly   IntPtr      samplerLinear;
    internal readonly   IntPtr      samplerNearest;
    internal readonly   IntPtr[]    pipelines;          // one graphics pipeline per BlendState

    public Sdl3GpuBackend(IntPtr device, SDL.GPUTextureFormat targetFormat, IGuiAssets assets)
        : base(assets)
    {
        this.device = device;

        var linearInfo = new SDL.GPUSamplerCreateInfo {
            MinFilter       = SDL.GPUFilter.Linear,
            MagFilter       = SDL.GPUFilter.Linear,
            MipmapMode      = SDL.GPUSamplerMipmapMode.Linear,
            AddressModeU    = SDL.GPUSamplerAddressMode.ClampToEdge,
            AddressModeV    = SDL.GPUFilter.Linear == 0 ? 0 : SDL.GPUSamplerAddressMode.ClampToEdge,
            AddressModeW    = SDL.GPUSamplerAddressMode.ClampToEdge,
            // MinLod          = 0,
            // MaxLod          = 32,
            // MaxAnisotropy   = 1
        };
        var nearestInfo = new SDL.GPUSamplerCreateInfo {
            MinFilter       = SDL.GPUFilter.Nearest,
            MagFilter       = SDL.GPUFilter.Nearest,
            MipmapMode      = SDL.GPUSamplerMipmapMode.Nearest,
            AddressModeU    = SDL.GPUSamplerAddressMode.ClampToEdge,
            AddressModeV    = SDL.GPUSamplerAddressMode.ClampToEdge,
            AddressModeW    = SDL.GPUSamplerAddressMode.ClampToEdge,
            // MinLod          = 0,
            // MaxLod          = 32,
            // MaxAnisotropy   = 1
        };

        samplerLinear   = SDL.CreateGPUSampler(device, linearInfo);
        samplerNearest  = SDL.CreateGPUSampler(device, nearestInfo);
        
        pipelines = Sdl3Pipeline.CreatePipelines(device, targetFormat);
    }

    protected override void Shutdown()
    {
        base.Shutdown();
        
        foreach (var pipeline in pipelines) {
            SDL.ReleaseGPUGraphicsPipeline(device, pipeline);
        }
        SDL.ReleaseGPUSampler(device, samplerLinear);
        SDL.ReleaseGPUSampler(device, samplerNearest);
    }

    public Sdl3GpuBatch CreateBatch(GuiHost host, int maxVertices)
    {
        var batch = new Sdl3GpuBatch(this, host, maxVertices) { UiType = UiType.NativeGui };
        InitBatch(batch);
        return batch;
    }

    public override SmTexture CreateTexture(string name, int width, int height, byte[] rgbaPixels)
    {
        var texture = new Sdl3Texture(device, name, width, height, rgbaPixels);
        texture.UploadTexture();
        return texture.AsSmTexture();
    }

    protected override SmBuffer<Vertex2D> CreateVertexBuffer(int vertexCount)
    {
        return new Sdl3Buffer<Vertex2D>(device, vertexCount, false);
    }

    protected override SmBuffer<uint> CreateIndexBuffer(int indexCount)
    {
        return new Sdl3Buffer<uint>(device, indexCount, true);
    }

    public override SmTexture LoadTexture(Stream stream, string name, SmTextureUsage usage = SmTextureUsage.TextureBinding | SmTextureUsage.CopyDst)
    {
        var image = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);
        var texture = new Sdl3Texture(device, name, image.width, image.height, image.data);
        texture.UploadTexture();
        return texture.AsSmTexture();
    }
}

