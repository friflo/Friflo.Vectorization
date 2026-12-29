// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using SDL3;


// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;

internal static class Sdl3Shader
{
    private static unsafe IntPtr CreateShader(
        string              entryPoint,
        IntPtr              device,
        ReadOnlySpan<byte>  bytes,
        SDL.GPUShaderStage  stage,
        uint                numSamplers,
        uint                numUniformBuffers)
    {
        fixed (byte* codePtr = bytes)
        {
            var createInfo = new SDL.GPUShaderCreateInfo
            {
                CodeSize            = (nuint)bytes.Length,
                Code                = (nint)codePtr,
                Entrypoint          = entryPoint,
                Format              = SDL.GPUShaderFormat.SPIRV,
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
