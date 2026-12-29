// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using SDL3;


// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;

internal static class Sdl3Effect
{
    /// <summary>
    /// Multiple pipelines are optional. They are used to support different <see cref="SDL.GPUColorTargetBlendState"/> configurations.
    /// </summary>
    internal static SDL.GPUColorTargetBlendState CreateBlendState(BlendState blendIndex)
    {
        switch (blendIndex)
        {
            case BlendState.Alpha: return new SDL.GPUColorTargetBlendState {
                SrcColorBlendFactor     = SDL.GPUBlendFactor.SrcAlpha,
                DstColorBlendFactor     = SDL.GPUBlendFactor.OneMinusSrcAlpha,
                ColorBlendOp            = SDL.GPUBlendOp.Add,
                SrcAlphaBlendFactor     = SDL.GPUBlendFactor.One,
                DstAlphaBlendFactor     = SDL.GPUBlendFactor.OneMinusSrcAlpha,
                AlphaBlendOp            = SDL.GPUBlendOp.Add,
                EnableBlend             = true
            };
            case BlendState.Opaque: return new SDL.GPUColorTargetBlendState {
                SrcColorBlendFactor     = SDL.GPUBlendFactor.One,
                DstColorBlendFactor     = SDL.GPUBlendFactor.Zero,
                ColorBlendOp            = SDL.GPUBlendOp.Add,
                SrcAlphaBlendFactor     = SDL.GPUBlendFactor.One,
                DstAlphaBlendFactor     = SDL.GPUBlendFactor.Zero,
                AlphaBlendOp            = SDL.GPUBlendOp.Add,
                EnableBlend             = false
            };
            case BlendState.Additive: return new SDL.GPUColorTargetBlendState {
                SrcColorBlendFactor     = SDL.GPUBlendFactor.SrcAlpha,
                DstColorBlendFactor     = SDL.GPUBlendFactor.One,
                ColorBlendOp            = SDL.GPUBlendOp.Add,
                SrcAlphaBlendFactor     = SDL.GPUBlendFactor.Zero,
                DstAlphaBlendFactor     = SDL.GPUBlendFactor.One,
                AlphaBlendOp            = SDL.GPUBlendOp.Add,
                EnableBlend             = true
            };
            case BlendState.Multiply: return new SDL.GPUColorTargetBlendState {
                SrcColorBlendFactor     = SDL.GPUBlendFactor.Zero,
                DstColorBlendFactor     = SDL.GPUBlendFactor.SrcColor,
                ColorBlendOp            = SDL.GPUBlendOp.Add,
                SrcAlphaBlendFactor     = SDL.GPUBlendFactor.Zero,
                DstAlphaBlendFactor     = SDL.GPUBlendFactor.One,
                AlphaBlendOp            = SDL.GPUBlendOp.Add,
                EnableBlend             = true
            };
            case BlendState.AddColors: return new SDL.GPUColorTargetBlendState {
                SrcColorBlendFactor     = SDL.GPUBlendFactor.SrcColor,
                DstColorBlendFactor     = SDL.GPUBlendFactor.One,
                ColorBlendOp            = SDL.GPUBlendOp.Add,
                SrcAlphaBlendFactor     = SDL.GPUBlendFactor.Zero,
                DstAlphaBlendFactor     = SDL.GPUBlendFactor.One,
                AlphaBlendOp            = SDL.GPUBlendOp.Add,
                EnableBlend             = true
            };
            case BlendState.SubtractColors: return new SDL.GPUColorTargetBlendState {
                SrcColorBlendFactor     = SDL.GPUBlendFactor.One,
                DstColorBlendFactor     = SDL.GPUBlendFactor.One,
                ColorBlendOp            = SDL.GPUBlendOp.ReverseSubtract,
                SrcAlphaBlendFactor     = SDL.GPUBlendFactor.Zero,
                DstAlphaBlendFactor     = SDL.GPUBlendFactor.One,
                AlphaBlendOp            = SDL.GPUBlendOp.Add,
                EnableBlend             = true
            };
        }
        throw new ArgumentOutOfRangeException(nameof(blendIndex));
    }
}