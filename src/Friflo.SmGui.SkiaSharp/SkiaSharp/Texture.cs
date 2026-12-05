// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Runtime.InteropServices;
using SkiaSharp;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SkiaSharp;


public sealed class SkiaSharpTexture : NativeTexture
{
    private             SKBitmap?   bitmap;
    private             bool        isDisposed;
    public              SKBitmap    Bitmap      => bitmap ?? throw TextureDisposedException();
    public   override   bool        IsDisposed  => isDisposed;

    internal SkiaSharpTexture(string name, int width, int height, byte[] pixels)
        : base(name, pixels, width, height)
    {
        // NOTE!  Using SKAlphaType.Premul resulted rendering glyphs with visible rectangle.
        bitmap      = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        int length  = Math.Min(pixels.Length, bitmap.ByteCount);
        // Copy pixel data into the bitmap's own buffer without pinning a GCHandle.
        pixels.AsSpan(0, length).CopyTo(bitmap.GetPixelSpan());
        
        /* Rejected approach. Pinning prevents moving array.  See an advantage for Skia using its unmanaged pixel buffer 
        bitmap = new SKBitmap();        
        // NOTE!  Using SKAlphaType.Premul resulted rendering glyphs with visible rectangle.
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        
        pixelsHandle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        
        // Pin the managed pixel buffer and bind it directly to the bitmap without copying.
        bitmap.InstallPixels(info, pixelsHandle.AddrOfPinnedObject(), info.RowBytes); */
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