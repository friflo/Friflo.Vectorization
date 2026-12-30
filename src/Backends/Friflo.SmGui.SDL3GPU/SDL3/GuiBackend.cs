// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.IO;
using System.Runtime.InteropServices;
using SDL3;

// ReSharper disable HeuristicUnreachableCode
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Global
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.SDL3GPU;

public sealed class Sdl3Backend : SmGuiBackend
{
    internal readonly   IntPtr          device;
    internal readonly   IntPtr          samplerLinear;
    internal readonly   IntPtr          samplerNearest;

    public Sdl3Backend(IntPtr device, IGuiAssets assets)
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
    }

    public override void Dispose()
    {
        base.Dispose();
        SDL.ReleaseGPUSampler(device, samplerLinear);
        SDL.ReleaseGPUSampler(device, samplerNearest);
    }

    public Sdl3Batch CreateBatch(GuiHost host, SDL.GPUTextureFormat targetFormat, int maxVertices)
    {
        var batch = new Sdl3Batch(this, host, targetFormat, maxVertices) { UiType = UiType.NativeGui };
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
        var createInfo = new SDL.GPUBufferCreateInfo {
            Usage = SDL.GPUBufferUsageFlags.Vertex,
            Size  = (uint)(vertexCount * Marshal.SizeOf<Vertex2D>())
        };
        var buffer = SDL.CreateGPUBuffer(device, createInfo);
        return new Sdl3Buffer<Vertex2D>(device, buffer, vertexCount);
    }

    protected override SmBuffer<uint> CreateIndexBuffer(int indexCount)
    {
        var createInfo = new SDL.GPUBufferCreateInfo {
            Usage = SDL.GPUBufferUsageFlags.Index,
            Size  = (uint)(indexCount * sizeof(uint))
        };
        var buffer = SDL.CreateGPUBuffer(device, createInfo);
        return new Sdl3Buffer<uint>(device, buffer, indexCount);
    }

    public override SmTexture LoadTexture(Stream stream, string name, SmTextureUsage usage = SmTextureUsage.TextureBinding | SmTextureUsage.CopyDst)
    {
        var image = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);
        var texture = new Sdl3Texture(device, name, image.width, image.height, image.data);
        texture.UploadTexture();
        return texture.AsSmTexture();
    }
}

