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

public sealed class Sdl3GpuBatch : SmBatch
{
    private  readonly   IntPtr      samplerLinear;      // the default sampler
    private  readonly   IntPtr      samplerNearest;
    private  readonly   IntPtr[]    pipelines;          // one graphics pipeline per BlendState

    internal Sdl3GpuBatch(Sdl3GpuBackend backend, GuiHost host, int maxVertices)
        : base(default, backend, host, maxVertices, null)
    {
        samplerLinear   = backend.samplerLinear;
        samplerNearest  = backend.samplerNearest;
        pipelines       = backend.pipelines;
    }

    protected override void InitBatch() { }


    public void DrawCommandList(IntPtr commandBuffer, in SDL.GPUColorTargetInfo colorTarget)
    {
        EndBatch();

        var scissor = new RectVector2(Vector2.Zero, viewport);

        var vertices = (Sdl3Buffer<Vertex2D>)gpuVertexBuffer;
        var indices  = (Sdl3Buffer<uint>)    gpuIndexBuffer;
        
        // --- copy pass
        // Upload vertices to GPU
        vertices.UploadBuffer(commandBuffer, 0, Vertices.Length);
        
        
        // --- render pass
        var pass = SDL.BeginGPURenderPass(commandBuffer, new ReadOnlySpan<SDL.GPUColorTargetInfo>(in colorTarget), 1, IntPtr.Zero);

        var vertexBinding = new SDL.GPUBufferBinding { Buffer = vertices.buffer, Offset = 0 };
        var indexBinding  = new SDL.GPUBufferBinding { Buffer = indices.buffer,  Offset = 0 };
        SDL.BindGPUVertexBuffers(pass, 0, new ReadOnlySpan<SDL.GPUBufferBinding>(in vertexBinding), 1);
        SDL.BindGPUIndexBuffer(pass, indexBinding, SDL.GPUIndexElementSize.IndexElementSize32Bit);

        int maxW = Math.Max(0, (int)viewport.X);
        int maxH = Math.Max(0, (int)viewport.Y);

        foreach (var cmd in DrawList)
        {
            if (!cmd.scissor.Equals(scissor)) {
                scissor = cmd.scissor;
                int x = Math.Clamp((int)scissor.pos.X, 0, maxW);
                int y = Math.Clamp((int)scissor.pos.Y, 0, maxH);
                var rect = new SDL.Rect {
                    X = x,
                    Y = y,
                    W = Math.Clamp((int)scissor.size.X, 0, maxW - x),
                    H = Math.Clamp((int)scissor.size.Y, 0, maxH - y)
                };
                SDL.SetGPUScissor(pass, rect);
            }

            var pipeline        = pipelines[(int)cmd.blendState];
            var sampler         = cmd.samplerFilter == SamplerFilter.Linear ? samplerLinear : samplerNearest;
            var sdlTexture      = (Sdl3Texture)cmd.texture.native;

            var uniform = new Draw2DUniform {
                projection = cmd.projection
            };
            ReadOnlySpan<byte> uniformBytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref uniform, 1));

            SDL.BindGPUGraphicsPipeline(pass, pipeline);
            SDL.PushGPUVertexUniformData(commandBuffer, 0, uniformBytes, (uint)Unsafe.SizeOf<Draw2DUniform>());

            var samplerBinding = new SDL.GPUTextureSamplerBinding {
                Texture = sdlTexture.Texture,
                Sampler = sampler
            };
            SDL.BindGPUFragmentSamplers(pass, 0, new ReadOnlySpan<SDL.GPUTextureSamplerBinding>(in samplerBinding), 1);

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

