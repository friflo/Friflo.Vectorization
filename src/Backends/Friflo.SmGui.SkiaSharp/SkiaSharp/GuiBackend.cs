// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.IO;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.SkiaSharp;

public sealed class SkiaSharpGuiBackend : SmGuiBackend
{
    public SkiaSharpGuiBackend(IGuiAssets assets) : base(assets) { }
    
    public SkiaSharpBatch CreateBatch(GuiHost host, int maxVertices = 60_000) {
        var batch = new SkiaSharpBatch(this, host, maxVertices) { UiType = UiType.NativeGui };
        InitBatch(batch);
        return batch;
    }
    
    public override SmTexture CreateTexture(string name, int width, int height, byte[] rgbaPixels)
    {
        var tex = new SkiaSharpTexture(name, width, height, rgbaPixels);
        return tex.AsSmTexture();
    }

    protected override SmBuffer<Vertex2D> CreateVertexBuffer(int vertexCount)
    {
        return new SkiaSharpVertexBuffer(vertexCount);
    }

    protected override SmBuffer<uint> CreateIndexBuffer(int indexCount)
    {
        return new SkiaSharpIndexBuffer(indexCount);
    }
    
    public override SmTexture LoadTexture(Stream stream, string name, SmTextureUsage usage = SmTextureUsage.TextureBinding | SmTextureUsage.CopyDst)
    {
        var image = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);
        var tex = new SkiaSharpTexture(name, image.width, image.height, image.data);
        return tex.AsSmTexture();
    }
}