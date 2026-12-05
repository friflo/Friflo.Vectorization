// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using SkiaSharp;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SkiaSharp;


public sealed class SkiaSharpTexture : NativeTexture
{
    private             SKBitmap?   bitmap;
    private             bool        isDisposed;
    public              SKBitmap    Bitmap      => bitmap ?? throw TextureDisposedException();
    public   override   bool        IsDisposed  => isDisposed;

    internal SkiaSharpTexture(SKBitmap bitmap, byte[] pixels, string name)
        : base(name, pixels, bitmap.Width, bitmap.Height)
    {
        this.bitmap = bitmap;
        int length = pixels.Length;
        var source = pixels.AsSpan(0, length);
        source.CopyTo(bitmap.GetPixelSpan());
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        bitmap?.Dispose();
        bitmap = null;
    }
}