// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.IO;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Godot;


public sealed class GodotGuiBackend : SmGuiBackend
{
    public      bool                IsDisposed => isDisposed;
    private     bool                isDisposed;
    internal    GodotGuiPipeline    pipeline;

    public GodotGuiBackend(IGuiAssets assets) : base(assets)
    {
        pipeline = new GodotGuiPipeline();
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        pipeline.Dispose();
        isDisposed = true;
        base.Dispose();
    }

    public GodotBatch CreateBatch(int maxVertices = 60_000)
    {
        var batch = new GodotBatch(this, maxVertices) { UiType = UiType.NativeGui };
        InitBatch(batch);
        return batch;
    }

    public override SmTexture CreateTexture(string name, int width, int height, byte[] rgbaPixels)
    {
        var native = new GodotOffscreenTexture(pipeline.rd, rgbaPixels, width, height, name);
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