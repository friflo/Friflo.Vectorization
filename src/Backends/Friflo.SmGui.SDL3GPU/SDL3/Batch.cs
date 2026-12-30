// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SDL3;


// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;

public sealed class Sdl3Batch : SmBatch
{
    private  readonly   IntPtr      device;
    private  readonly   IntPtr      samplerLinear;      // the default sampler
    private  readonly   IntPtr      samplerNearest;
    private  readonly   IntPtr[]    pipelines;          // one graphics pipeline per BlendState

    internal Sdl3Batch(Sdl3Backend backend, GuiHost host, SDL.GPUTextureFormat targetFormat, int maxVertices)
        : base(default, backend, host, maxVertices, null)
    {
        device          = backend.device;
        samplerLinear   = backend.samplerLinear;
        samplerNearest  = backend.samplerNearest;
        pipelines       = Sdl3Pipeline.CreatePipelines(device, targetFormat);
    }

    protected override void InitBatch() { }


    public unsafe void DrawCommandList(IntPtr commandBuffer, IntPtr swapchainTexture, uint width, uint height)
    {
        EndBatch();

        var scissor = new RectVector2(Vector2.Zero, viewport);

        var vertices = (Sdl3Buffer<Vertex2D>)gpuVertexBuffer;
        var indices  = (Sdl3Buffer<uint>)    gpuIndexBuffer;
        
        // --- copy pass
        vertices.UploadBuffer(commandBuffer, 0, Vertices.Length);
        
        
        // --- render pass
        var colorTarget = new SDL.GPUColorTargetInfo {
            Texture     = swapchainTexture,
            ClearColor  = new SDL.FColor { R = 0.5f, G = 0.5f, B = 0.5f, A = 1.0f },
            LoadOp      = SDL.GPULoadOp.Clear,
            StoreOp     = SDL.GPUStoreOp.Store
        };
        var pass = SDL.BeginGPURenderPass(commandBuffer, (nint)(&colorTarget), 1, IntPtr.Zero);

        var vertexBinding = new SDL.GPUBufferBinding { Buffer = vertices.buffer, Offset = 0 };
        var indexBinding  = new SDL.GPUBufferBinding { Buffer = indices.buffer,  Offset = 0 };
        SDL.BindGPUVertexBuffers(pass, 0, (nint)(&vertexBinding), 1);
        SDL.BindGPUIndexBuffer(pass, indexBinding, SDL.GPUIndexElementSize.IndexElementSize32Bit);

        foreach (var cmd in DrawList)
        {
            if (!cmd.scissor.Equals(scissor)) {
                scissor = cmd.scissor;
                var rect = new SDL.Rect {
                    X = (int)scissor.pos.X,
                    Y = (int)scissor.pos.Y,
                    W = (int)scissor.size.X,
                    H = (int)scissor.size.Y
                };
                SDL.SetGPUScissor(pass, rect);
            }

            var pipeline        = pipelines[(int)cmd.blendState];
            var sampler         = cmd.samplerFilter == SamplerFilter.Linear ? samplerLinear : samplerNearest;
            var sdlTexture      = (Sdl3Texture)cmd.texture.native;

            var uniform = new Draw2DUniform {
                projection = cmd.projection
            };

            SDL.BindGPUGraphicsPipeline(pass, pipeline);
            SDL.PushGPUVertexUniformData(commandBuffer, 0, (nint)(&uniform), (uint)Unsafe.SizeOf<Draw2DUniform>());

            var samplerBinding = new SDL.GPUTextureSamplerBinding {
                Texture = sdlTexture.Texture,
                Sampler = sampler
            };
            SDL.BindGPUFragmentSamplers(pass, 0, (nint)(&samplerBinding), 1);

            SDL.DrawGPUIndexedPrimitives(pass, (uint)cmd.indexView.length, 1, (uint)cmd.indexView.offset, cmd.vertexView.offset, 0);
        }
        SDL.EndGPURenderPass(pass);
    }
}

[StructLayout(LayoutKind.Sequential)]
internal struct Draw2DUniform
{
    // Orthographic projection matrix (converts pixel coordinates to NDC)
    public Matrix4x4 projection;
}

