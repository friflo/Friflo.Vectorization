// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if false

using SDL3;


// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;

public static class Sdl3Extensions
{
    public static SmTexture AsSmTexture(this Sdl3Texture texture) {
        return new SmTexture(texture, (ulong)texture.Texture);
    }

    public static Sdl3Texture AsGpuTexture(in this SmTexture tmTexture) {
        return (Sdl3Texture)tmTexture.native;
    }

    private const float Scale = 1 / 255f;
    public static SDL.FColor AsGpuColor(this Color32 c) => new SDL.FColor {
        R = c.R * Scale,
        G = c.G * Scale,
        B = c.B * Scale,
        A = c.A * Scale
    };
}

#endif