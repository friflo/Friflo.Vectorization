// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Runtime.CompilerServices;
using SDL3;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;


internal static class Sdl3Pipeline
{
    /// <summary> Create multiple pipelines. A single would be sufficient, if not supporting <see cref="BlendState"/>. </summary>
    internal static unsafe IntPtr[] CreatePipelines(IntPtr device, SDL.GPUTextureFormat targetFormat)
    {
        var format = SDL.GetGPUShaderFormats(device) & (SDL.GPUShaderFormat.SPIRV | SDL.GPUShaderFormat.DXIL | SDL.GPUShaderFormat.MetalLib);

        // Vertex shader uses cbuffer ImUniforms (slot 0), fragment shader uses Texture2D + SamplerState (slot 0)
        var vertShader = CreateShader("Friflo.SmGui.SDL3GPU.shaders.draw2d.vert", "vs_main", device, format, SDL.GPUShaderStage.Vertex,   numSamplers: 0, numUniformBuffers: 1);
        var fragShader = CreateShader("Friflo.SmGui.SDL3GPU.shaders.draw2d.frag", "fs_main", device, format, SDL.GPUShaderStage.Fragment, numSamplers: 1, numUniformBuffers: 0);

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
                VertexShader   = vertShader,
                FragmentShader = fragShader,
                PrimitiveType  = SDL.GPUPrimitiveType.TriangleList,
                VertexInputState = new SDL.GPUVertexInputState {
                    VertexBufferDescriptions      = (nint)(&vertexBufferDesc),
                    NumVertexBuffers              = 1,
                    VertexAttributes              = (nint)vertexAttributes,
                    NumVertexAttributes           = 3
                },
                TargetInfo = new SDL.GPUGraphicsPipelineTargetInfo {
                    ColorTargetDescriptions       = (nint)(&colorTarget),
                    NumColorTargets               = 1
                }
            };

            pipelines[index] = SDL.CreateGPUGraphicsPipeline(device, createInfo);
        }

        // Release shader modules once all pipelines are created
        SDL.ReleaseGPUShader(device, fragShader);
        SDL.ReleaseGPUShader(device, vertShader);

        return pipelines;
    }

    private static unsafe IntPtr CreateShader(
        string              resource,     
        string              entryPoint,
        IntPtr              device,
        SDL.GPUShaderFormat format,
        SDL.GPUShaderStage  stage,
        uint                numSamplers,
        uint                numUniformBuffers)
    {
        var assembly = typeof(Sdl3Pipeline).Assembly;
        resource = format switch  {
            SDL.GPUShaderFormat.SPIRV       => resource + ".spv",
            SDL.GPUShaderFormat.DXIL        => resource + ".dxil",
            SDL.GPUShaderFormat.MetalLib    => "Friflo.SmGui.SDL3GPU.shaders.draw2d.metallib",
            _ => throw  new NotImplementedException($"Shader format {format} not implemented.")
        };
            
        using var stream = assembly.GetManifestResourceStream(resource)!;

        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        
        fixed (byte* codePtr = bytes)
        {
            var createInfo = new SDL.GPUShaderCreateInfo
            {
                CodeSize            = (nuint)bytes.Length,
                Code                = (nint)codePtr,
                Entrypoint          = entryPoint,
                Format              = format,
                Stage               = stage,
                NumSamplers         = numSamplers,
                NumStorageTextures  = 0,
                NumStorageBuffers   = 0,
                NumUniformBuffers   = numUniformBuffers
            };

            return SDL.CreateGPUShader(device, createInfo);
        }
    }
}
