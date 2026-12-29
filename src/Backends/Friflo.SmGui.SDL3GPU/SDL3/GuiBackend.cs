// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if false

using System;
using System.IO;


// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Global
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.SDL3GPU;

public sealed class Sdl3Backend : SmGuiBackend
{
    private  readonly   GpuDevice       device;
    internal readonly   GpuSampler      samplerLinear;
    internal readonly   GpuSampler      samplerNearest;
    
    public Sdl3Backend(GpuDevice device, IGuiAssets assets) : base(assets) {
        this.device             = device;
        samplerLinear   = device.CreateSampler(new GpuSamplerDescriptor { label = "Linear Sampler",  magFilter = FilterMode.Linear,  minFilter = FilterMode.Linear  });
        samplerNearest  = device.CreateSampler(new GpuSamplerDescriptor { label = "Nearest Sampler", magFilter = FilterMode.Nearest, minFilter = FilterMode.Nearest });
    }
    
    public override void Dispose() {
        base.Dispose();
        samplerLinear.Dispose();
        samplerNearest.Dispose();
    }
    
    public Sdl3Batch CreateBatch(GuiHost host, TextureFormat targetFormat, int maxVertices) {
        var batch = new Sdl3Batch(this, host, targetFormat, maxVertices) { UiType = UiType.NativeGui };
        InitBatch(batch);
        return batch;
    }
    
    public override SmTexture CreateTexture(string name, int width, int height, byte[] rgbaPixels)
    {
        var texture = device.CreateTexture(new GpuTextureDescriptor {
            label   = name,
            size    = [width, height],
            format  = TextureFormat.RGBA8Unorm,
            usage   = TextureUsage.TextureBinding | TextureUsage.CopyDst
        });
        texture.Write(rgbaPixels, bytesPerRow: width * 4, rowsPerImage: height);

        var textureView = texture.CreateView(); // Note: textures created via SmGui use always the default GpuTextureView
        var native = new Sdl3Texture(name, width, height, rgbaPixels, textureView);
        return native.AsSmTexture();
    }

    protected override SmBuffer<Vertex2D> CreateVertexBuffer(int vertexCount)
    {
        var vertices = new Memory<Vertex2D>(new Vertex2D[vertexCount]);
        var buffer   = device.CreateBuffer(vertices, "SmBatch Vertices", BufferProfile.StaticIn, BufferType.Vertex);
        return new Sdl3Buffer<Vertex2D>(buffer);
    }

    protected override SmBuffer<uint> CreateIndexBuffer(int indexCount)
    {
        var indices = new Memory<uint>(new uint[indexCount]);
        var buffer  = device.CreateBuffer(indices, "SmBatch Indices", BufferProfile.StaticIn, BufferType.Index);
        return new Sdl3Buffer<uint>(buffer);
    }
    
    public override SmTexture LoadTexture(Stream stream, string name, SmTextureUsage usage = SmTextureUsage.TextureBinding | SmTextureUsage.CopyDst)
    {
        var image = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);

        var texture = device.CreateTexture(new GpuTextureDescriptor {
            label  = name,
            size   = [image.width, image.height],
            format = TextureFormat.RGBA8Unorm,
            usage  = (TextureUsage)usage
        });
        texture.Write(image.data, bytesPerRow: image.width * 4, rowsPerImage: image.height);
        
        var textureView = texture.CreateView(); // Note: textures created via SmGui use always the default GpuTextureView
        var native = new Sdl3Texture(name, image.width, image.height, image.data, textureView);
        return native.AsSmTexture();
    }
}

#endif