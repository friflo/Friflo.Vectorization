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
        pipelines       = CreatePipelines(device, targetFormat);
    }

    protected override void InitBatch() { }

    // SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM / SDL_GPU_TEXTUREFORMAT_B8G8R8A8_UNORM
    /// <summary> Create multiple pipelines. A single would be sufficient, if not supporting <see cref="BlendState"/>. </summary>
    private static unsafe IntPtr[] CreatePipelines(IntPtr device, SDL.GPUTextureFormat targetFormat)
    {
        var pipelines = new IntPtr[6];
        var vertexAttributes = stackalloc SDL.GPUVertexAttribute[3];
        vertexAttributes[0] = new SDL.GPUVertexAttribute { Location = 0, BufferSlot = 0, Format = SDL.GPUVertexElementFormat.Float2,       Offset = 0  }; // Vertex2D.position
        vertexAttributes[1] = new SDL.GPUVertexAttribute { Location = 1, BufferSlot = 0, Format = SDL.GPUVertexElementFormat.Float2,       Offset = 8  }; // Vertex2D.uv
        vertexAttributes[2] = new SDL.GPUVertexAttribute { Location = 2, BufferSlot = 0, Format = SDL.GPUVertexElementFormat.Ubyte4Norm,   Offset = 16 }; // Vertex2D.color

        var vertexBufferDesc = new SDL.GPUVertexBufferDescription {
            Slot                = 0,
            Pitch               = (uint)Unsafe.SizeOf<Vertex2D>(),
            InputRate           = SDL.GPUVertexInputRate.Vertex,
            InstanceStepRate    = 0
        };

        for (int index = 0; index < pipelines.Length; index++) {
            var blendIndex  = (BlendState)index;
            var blendState  = Sdl3Effect.CreateBlendState(blendIndex);

            var colorTarget = new SDL.GPUColorTargetDescription {
                Format      = targetFormat,
                BlendState  = blendState
            };

            var createInfo = new SDL.GPUGraphicsPipelineCreateInfo {
                PrimitiveType = SDL.GPUPrimitiveType.TriangleList,
                VertexInputState = new SDL.GPUVertexInputState {
                    VertexBufferDescriptions      = (nint)(&vertexBufferDesc),
                    NumVertexBuffers              = 1,
                    VertexAttributes               = (nint)(&vertexAttributes),
                    NumVertexAttributes           = 3
                },
                TargetInfo = new SDL.GPUGraphicsPipelineTargetInfo {
                    ColorTargetDescriptions       = (nint)(&colorTarget),
                    NumColorTargets               = 1
                }
            };

            pipelines[index] = SDL.CreateGPUGraphicsPipeline(device, createInfo);
        }
        return pipelines;
    }

    public unsafe void DrawCommandList(IntPtr commandBuffer, IntPtr swapchainTexture, uint width, uint height)
    {
        EndBatch();

        var scissor = new RectVector2(Vector2.Zero, viewport);

        var vertices = (Sdl3Buffer<Vertex2D>)gpuVertexBuffer;
        var indices  = (Sdl3Buffer<uint>)    gpuIndexBuffer;

        var colorTargetInfo = new SDL.GPUColorTargetInfo {
            Texture = swapchainTexture,
            LoadOp  = SDL.GPULoadOp.Load,
            StoreOp = SDL.GPUStoreOp.Store
        };

        var pass = SDL.BeginGPURenderPass(commandBuffer, (nint)(&colorTargetInfo), 1, IntPtr.Zero);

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

            SDL.DrawGPUIndexedPrimitives(pass, (uint)cmd.vertexView.length, 1, (uint)cmd.indexView.offset, cmd.vertexView.offset, 0);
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

