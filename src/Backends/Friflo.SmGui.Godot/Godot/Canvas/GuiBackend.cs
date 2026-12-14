// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

// file: GuiBackend.cs
using System;
using System.IO;
using Godot;


// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Godot;

public sealed class GodotCanvasBackend : SmGuiBackend
{
    // internal readonly   GpuSampler      samplerLinear;
    // internal readonly   GpuSampler      samplerNearest;
    
    public GodotCanvasBackend(IGuiAssets assets) : base(assets) {
        // samplerLinear   = device.CreateSampler(new GpuSamplerDescriptor { label = "Linear Sampler",  magFilter = FilterMode.Linear,  minFilter = FilterMode.Linear  });
        // samplerNearest  = device.CreateSampler(new GpuSamplerDescriptor { label = "Nearest Sampler", magFilter = FilterMode.Nearest, minFilter = FilterMode.Nearest });
    }
    
    public GodotCanvasBatch CreateBatch(int maxVertices = 60_000) {
        var batch = new GodotCanvasBatch(this, maxVertices) { UiType = UiType.NativeGui };
        InitBatch(batch);
        return batch;
    }
    
    public override SmTexture CreateTexture(string name, int width, int height, byte[] rgbaPixels)
    {
        var image       = Image.CreateFromData(width, height, false, Image.Format.Rgba8, rgbaPixels);
        var texture2D   = ImageTexture.CreateFromImage(image);
        image.SetName(name);
        texture2D.SetName(name);
        var native = new GodotCanvasTexture(texture2D, rgbaPixels, name);
        return native.AsSmTexture();
    }

    // Godot canvas items read vertices and indices from CPU memory when adding the triangle array.
    // So there is no GPU buffer to create.
    protected override SmBuffer<Vertex2D> CreateVertexBuffer(int vertexCount)
    {
        return new GodotCanvasVertexBuffer(vertexCount);
    }

    protected override SmBuffer<uint> CreateIndexBuffer(int indexCount)
    {
        return new GodotCanvasIndexBuffer(indexCount);
    }
    
    public override SmTexture LoadTexture(Stream stream, string name, SmTextureUsage usage = SmTextureUsage.TextureBinding | SmTextureUsage.CopyDst)
    {
        var imageAsset = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);
        return CreateTexture(name, imageAsset.width, imageAsset.height, imageAsset.data);
    }
}
