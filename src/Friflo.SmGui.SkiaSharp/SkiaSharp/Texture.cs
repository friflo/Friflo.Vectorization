// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using SkiaSharp;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SkiaSharp;


public sealed class SkiaSharpTexture : NativeTexture
{
    private             SKBitmap?   bitmap;
    private             GCHandle    pixelsHandle;
    private             bool        isDisposed;
    public              SKBitmap    Bitmap      => bitmap ?? throw TextureDisposedException();
    public   override   bool        IsDisposed  => isDisposed;

    internal SkiaSharpTexture(string name, int width, int height, byte[] pixels)
        : base(name, pixels, width, height)
    {
        bitmap = new SKBitmap();
        
        // NOTE!  Using SKAlphaType.Premul resulted rendering glyphs with visible rectangle.
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        
        pixelsHandle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        
        // Pin the managed pixel buffer and bind it directly to the bitmap without copying.
        bitmap.InstallPixels(info, pixelsHandle.AddrOfPinnedObject(), info.RowBytes);
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        bitmap?.Dispose();
        bitmap = null;
        if (pixelsHandle.IsAllocated) {
            pixelsHandle.Free();
        }
    }
}