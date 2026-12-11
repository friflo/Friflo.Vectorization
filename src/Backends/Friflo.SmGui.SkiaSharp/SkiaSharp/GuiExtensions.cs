// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using SkiaSharp;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SkiaSharp;

public static class SkiaSharpGuiExtensions
{
    public static SmTexture AsSmTexture(this SkiaSharpTexture texture)
    {
        return new SmTexture(texture, 0);
    }
    
    public static SkiaSharpTexture AsGpuTexture(in this SmTexture smTexture)
    {
        return (SkiaSharpTexture)smTexture.native;
    }
    
    public static SKColor AsSkColor (this Color32 c) => new(c.R, c.G, c.B, c.A);
}