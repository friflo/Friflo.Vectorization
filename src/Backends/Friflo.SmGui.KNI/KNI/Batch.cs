// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vector2 = System.Numerics.Vector2;
using XnaBlendState = Microsoft.Xna.Framework.Graphics.BlendState;


// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.KNI;

public sealed class KniBatch : SmBatch
{
    private readonly    SamplerState    samplerLinear;
    private readonly    SamplerState    samplerNearest;
    private readonly    XnaBlendState[] blendStates;
    
    internal KniBatch(KniGuiBackend backend, GuiHost host, int maxVertices)
        : base(default, backend, host, maxVertices, null)
    {
        samplerLinear   = backend.samplerLinear;
        samplerNearest  = backend.samplerNearest;
        blendStates     = backend.blendStates;
    }

    protected override void InitBatch() { }

    
    private BasicEffect? basicEffect;
    
    private readonly RasterizerState rasterizerState = new() {
        CullMode                = CullMode.None,
        DepthBias               = 0,
        FillMode                = FillMode.Solid,
        MultiSampleAntiAlias    = false,
        ScissorTestEnable       = true,
        SlopeScaleDepthBias     = 0
    };
    
    public void DrawCommandList(GraphicsDevice graphicsDevice, int x, int y, int width, int height)
    {
        EndBatch();
        
        var lastViewport    = graphicsDevice.Viewport;
        var lastScissorBox  = graphicsDevice.ScissorRectangle;
        
        graphicsDevice.BlendFactor          = Color.White;
        graphicsDevice.BlendState           = Microsoft.Xna.Framework.Graphics.BlendState.NonPremultiplied;
        graphicsDevice.RasterizerState      = rasterizerState;
        graphicsDevice.DepthStencilState    = DepthStencilState.DepthRead;
        
        graphicsDevice.Viewport             = new Viewport(x, y, width, height);
        
        var scissor = new RectVector2(Vector2.Zero, viewport);

        var vertexBuffer    = ((KniVertexBuffer)gpuVertexBuffer).vertexBuffer;
        var indices         = ((KniIndexBuffer) gpuIndexBuffer).indexBuffer;

        // Upload vertices to GPU
        gpuVertexBuffer.Write(0, Vertices.Length);

        graphicsDevice.SetVertexBuffer(vertexBuffer);
        graphicsDevice.Indices = indices;
        
        foreach (var cmd in DrawList)
        {
            if (!cmd.scissor.Equals(scissor)) {
                scissor = cmd.scissor;
                graphicsDevice.ScissorRectangle = new Rectangle((int)scissor.pos.X, (int)scissor.pos.Y, (int)scissor.size.X, (int)scissor.size.Y);
            }
            var texture2D   = ((KniTexture)cmd.texture.native).Texture2D;
            var vertexView  = cmd.vertexView;
            var indexView   = cmd.indexView;
            
            var projection = cmd.projection;
            ref var kniProjection = ref Unsafe.As<Matrix4x4, Matrix>(ref projection);
            
            var effect = basicEffect  ??= new BasicEffect(graphicsDevice);
            effect.World                = Matrix.Identity;
            effect.View                 = Matrix.Identity;
            effect.Projection           = kniProjection;
            effect.TextureEnabled       = true;
            effect.Texture              = texture2D;
            effect.VertexColorEnabled   = true;
            
            foreach (var pass in effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                // Apply after pass.Apply() so effect state does not overwrite them.
                graphicsDevice.BlendState       = blendStates[(int)cmd.blendState];
                graphicsDevice.SamplerStates[0] = cmd.samplerFilter == SamplerFilter.Linear ? samplerLinear : samplerNearest;
                graphicsDevice.DrawIndexedPrimitives(PrimitiveType.TriangleList, vertexView.offset, indexView.offset, indexView.length / 3);
            }
        }
        
        graphicsDevice.Viewport         = lastViewport;
        graphicsDevice.ScissorRectangle = lastScissorBox;
    }
}