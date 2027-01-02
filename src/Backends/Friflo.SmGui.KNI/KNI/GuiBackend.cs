// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using XnaBlendState = Microsoft.Xna.Framework.Graphics.BlendState;


// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.KNI;

public sealed class KniGuiBackend : SmGuiBackend
{
    private  readonly   GraphicsDevice  device;
    internal readonly   SamplerState    samplerLinear;
    internal readonly   SamplerState    samplerNearest;
    internal readonly   XnaBlendState[] blendStates;
    
    public KniGuiBackend(GraphicsDevice device, IGuiAssets assets) : base(assets) {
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
        blendStates = new XnaBlendState[6];
        for (int n = 0; n < blendStates.Length; n++) {
            blendStates[n] = CreateBlendState((BlendState)n);
        }
    }
    
    protected override void Shutdown()
    {
        foreach (var blendState in blendStates) {
            blendState.Dispose();
        }
        samplerLinear.Dispose();
        samplerNearest.Dispose();
        base.Shutdown();
    }
    
    public KniBatch CreateBatch(GuiHost host, int maxVertices) {
        var batch = new KniBatch(this, host, maxVertices) { UiType = UiType.NativeGui };
        InitBatch(batch);
        return batch;
    }
    
    public override SmTexture CreateTexture(string name, int width, int height, byte[] rgbaPixels)
    {
        var texture2D = new Texture2D(device, width, height, false, SurfaceFormat.Color);
        texture2D.SetData(rgbaPixels);
        texture2D.Name = name;
        var native = new KniTexture(texture2D, rgbaPixels, name);
        return native.AsSmTexture();
    }

    protected override SmBuffer<Vertex2D> CreateVertexBuffer(int vertexCount)
    {
        var vertexBuffer = new VertexBuffer(device, KniVertexBuffer.VertexDeclaration, vertexCount, BufferUsage.None);
        return new KniVertexBuffer(vertexBuffer);
    }

    protected override SmBuffer<uint> CreateIndexBuffer(int indexCount)
    {
        var indices = new IndexBuffer(device, IndexElementSize.ThirtyTwoBits, indexCount, BufferUsage.None);
        return new KniIndexBuffer(indices);
    }
    
    public override SmTexture LoadTexture(Stream stream, string name, SmTextureUsage usage = SmTextureUsage.TextureBinding | SmTextureUsage.CopyDst)
    {
        var image = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);
        var texture2D = new Texture2D(device, image.width, image.height, false, SurfaceFormat.Color);
        texture2D.SetData(image.data);
        texture2D.Name = name;
        var native = new KniTexture(texture2D, image.data, name);
        return native.AsSmTexture();
    }
    
    private static XnaBlendState CreateBlendState(BlendState mode)
    {
        return mode switch
        {
            BlendState.Alpha => new XnaBlendState
            {
                ColorSourceBlend        = Blend.SourceAlpha,
                ColorDestinationBlend   = Blend.InverseSourceAlpha,
                ColorBlendFunction      = BlendFunction.Add,
                AlphaSourceBlend        = Blend.One,
                AlphaDestinationBlend   = Blend.InverseSourceAlpha,
                AlphaBlendFunction      = BlendFunction.Add,
            },
            BlendState.Opaque => new XnaBlendState
            {
                ColorSourceBlend        = Blend.One,
                ColorDestinationBlend   = Blend.Zero,
                ColorBlendFunction      = BlendFunction.Add,
                AlphaSourceBlend        = Blend.One,
                AlphaDestinationBlend   = Blend.Zero,
                AlphaBlendFunction      = BlendFunction.Add,
            },
            BlendState.Additive => new XnaBlendState
            {
                ColorSourceBlend        = Blend.SourceAlpha,
                ColorDestinationBlend   = Blend.One,
                ColorBlendFunction      = BlendFunction.Add,
                AlphaSourceBlend        = Blend.Zero,
                AlphaDestinationBlend   = Blend.One,
                AlphaBlendFunction      = BlendFunction.Add,
            },
            BlendState.Multiply => new XnaBlendState
            {
                ColorSourceBlend        = Blend.Zero,
                ColorDestinationBlend   = Blend.SourceColor,
                ColorBlendFunction      = BlendFunction.Add,
                AlphaSourceBlend        = Blend.Zero,
                AlphaDestinationBlend   = Blend.One,
                AlphaBlendFunction      = BlendFunction.Add,
            },
            BlendState.AddColors => new XnaBlendState
            {
                ColorSourceBlend        = Blend.SourceColor,
                ColorDestinationBlend   = Blend.One,
                ColorBlendFunction      = BlendFunction.Add,
                AlphaSourceBlend        = Blend.Zero,
                AlphaDestinationBlend   = Blend.One,
                AlphaBlendFunction      = BlendFunction.Add,
            },
            BlendState.SubtractColors => new XnaBlendState
            {
                ColorSourceBlend        = Blend.One,
                ColorDestinationBlend   = Blend.One,
                ColorBlendFunction      = BlendFunction.ReverseSubtract,
                AlphaSourceBlend        = Blend.Zero,
                AlphaDestinationBlend   = Blend.One,
                AlphaBlendFunction      = BlendFunction.Add,
            },
            _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };
    }
}
