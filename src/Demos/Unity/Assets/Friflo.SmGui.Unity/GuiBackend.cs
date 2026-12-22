// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using System.IO;
using UnityEngine;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Unity;


public sealed class UnityGuiBackend : SmGuiBackend
{
    private             bool            isDisposed;
    internal readonly   SmGuiPipeline   pipeline;

    public UnityGuiBackend(IGuiAssets? assets = null)
        : base(assets ?? SmGuiPipeline.Instance.assets)
    {
        pipeline = SmGuiPipeline.Instance;
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        base.Dispose();
    }

    public UnityBatch CreateBatch(int maxVertices = 60_000)
    {
        var batch = new UnityBatch(this, maxVertices) { UiType = UiType.NativeGui };
        InitBatch(batch);
        return batch;
    }

    public override SmTexture CreateTexture(string name, int width, int height, byte[] rgbaPixels)
    {
        var native = new UnityOffscreenTexture(rgbaPixels, width, height, FilterMode.Bilinear, name);
        return native.AsSmTexture();
    }

    protected override SmBuffer<Vertex2D> CreateVertexBuffer(int vertexCount)
    {
        return new UnityOffscreenBuffer<Vertex2D>(this, vertexCount, true);
    }

    protected override SmBuffer<uint> CreateIndexBuffer(int indexCount)
    {
        return new UnityOffscreenBuffer<uint>(this, indexCount, false);
    }

    public override SmTexture LoadTexture(Stream stream, string name, SmTextureUsage usage = SmTextureUsage.TextureBinding | SmTextureUsage.CopyDst)
    {
        var image = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);
        return CreateTexture(name, image.width, image.height, image.data);
    }
}