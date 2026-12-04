// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using SkiaSharp;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SkiaSharp;


public sealed class SkiaSharpTexture : IDisposable
{
    public   readonly   SKBitmap    bitmap;
    internal readonly   byte[]      pixels;
    internal readonly   string      name;
    private             bool        isDisposed;
    
    public   override   string      ToString() {
        if (isDisposed) {
            return $"'{name}' - disposed";
        }
        return $"'{name}' {bitmap.Width} x {bitmap.Height}";
    }

    internal SkiaSharpTexture(SKBitmap bitmap, byte[] pixels, string name)
    {
        this.bitmap = bitmap;
        this.pixels = pixels;
        this.name   = name;
    }

    public void Dispose() {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        bitmap.Dispose();
    }
}