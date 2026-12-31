// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.IO;
using Microsoft.Xna.Framework.Graphics;


// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.MonoGame;

public sealed class MonoGameGuiBackend : SmGuiBackend
{
    private  readonly   GraphicsDevice  device;
    internal readonly   SamplerState    samplerLinear;
    internal readonly   SamplerState    samplerNearest;
    
    public MonoGameGuiBackend(GraphicsDevice device, IGuiAssets assets)
        : base(assets)
    {
        this.device = device;
        samplerLinear = new SamplerState {
            Filter   = TextureFilter.Linear,
            AddressU = TextureAddressMode.Clamp,
            AddressV = TextureAddressMode.Clamp,
            AddressW = TextureAddressMode.Clamp
        };
        samplerNearest = new SamplerState {
            Filter   = TextureFilter.Point,
            AddressU = TextureAddressMode.Clamp,
            AddressV = TextureAddressMode.Clamp,
            AddressW = TextureAddressMode.Clamp
        };
    }

    public override void Dispose()
    {
        samplerLinear.Dispose();
        samplerNearest.Dispose();
        base.Dispose();
    }

    public MonoGameBatch CreateBatch(GuiHost host, int maxVertices) {
        var batch = new MonoGameBatch(this, host, maxVertices) { UiType = UiType.NativeGui };
        InitBatch(batch);
        return batch;
    }
    
    public override SmTexture CreateTexture(string name, int width, int height, byte[] rgbaPixels)
    {
        var texture2D = new Texture2D(device, width, height, false, SurfaceFormat.Color);
        texture2D.SetData(rgbaPixels);
        texture2D.Name = name;
        var native = new MonoGameTexture(texture2D, rgbaPixels, name);
        return native.AsSmTexture();
    }

    protected override SmBuffer<Vertex2D> CreateVertexBuffer(int vertexCount)
    {
        var vertexBuffer = new VertexBuffer(device, MonoGameVertexBuffer.VertexDeclaration, vertexCount, BufferUsage.None);
        return new MonoGameVertexBuffer(vertexBuffer);
    }

    protected override SmBuffer<uint> CreateIndexBuffer(int indexCount)
    {
        var indices = new IndexBuffer(device, IndexElementSize.ThirtyTwoBits, indexCount, BufferUsage.None);
        return new MonoGameIndexBuffer(indices);
    }
    
    public override SmTexture LoadTexture(Stream stream, string name, SmTextureUsage usage = SmTextureUsage.TextureBinding | SmTextureUsage.CopyDst)
    {
        var imageAsset = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);
        return CreateTexture(name, imageAsset.width, imageAsset.height, imageAsset.data);
    }
}
