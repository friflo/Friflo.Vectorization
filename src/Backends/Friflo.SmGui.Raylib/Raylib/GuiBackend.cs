// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.IO;
using Raylib_cs;

// ReSharper disable SuggestVarOrType_BuiltInTypes
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Raylib;

public sealed class RaylibGuiBackend : SmGuiBackend
{
    public RaylibGuiBackend(IGuiAssets assets) : base(assets) {
    }

    public RaylibBatch CreateBatch(GuiHost host, int maxVertices = 60_000) {
        var batch = new RaylibBatch(this, host, maxVertices) { UiType = UiType.NativeGui };
        InitBatch(batch);
        return batch;
    }

    public override unsafe SmTexture CreateTexture(string name, int width, int height, byte[] rgbaPixels)
    {
        fixed (byte* ptr = rgbaPixels) {
            // Upload RGBA8 pixels directly via rlgl without requiring Raylib.LoadTextureFromImage.
            uint id = Rlgl.LoadTexture(ptr, width, height, PixelFormat.UncompressedR8G8B8A8, 1);
            var texture = new Texture2D {
                Id      = id,
                Width   = width,
                Height  = height,
                Mipmaps = 1,
                Format  = PixelFormat.UncompressedR8G8B8A8
            };
            var raylibTexture = new RaylibTexture(texture, rgbaPixels, name);
            return raylibTexture.AsSmTexture();
        }
    }

    protected override SmBuffer<Vertex2D> CreateVertexBuffer(int vertexCount) {
        return new RaylibVertexBuffer(vertexCount);
    }

    protected override SmBuffer<uint> CreateIndexBuffer(int indexCount) {
        return new RaylibIndexBuffer(indexCount);
    }

    public override SmTexture LoadTexture(Stream stream, string name, SmTextureUsage usage = SmTextureUsage.TextureBinding | SmTextureUsage.CopyDst) {
        var imageAsset = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);
        return CreateTexture(name, imageAsset.width, imageAsset.height, imageAsset.data);
    }
}