// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using SkiaSharp;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SkiaSharp;


public sealed class SkiaSharpTexture : NativeTexture
{
    private             SKImage?    image;
    private             bool        isDisposed;
    public              SKImage     Image       => image ?? throw TextureDisposedException();
    public   override   bool        IsDisposed  => isDisposed;

    internal SkiaSharpTexture(string name, int width, int height, byte[] pixels)
        : base(name, pixels, width, height)
    {
        // NOTE!  Using SKAlphaType.Premul resulted rendering glyphs with visible rectangle.
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        int length = Math.Min(pixels.Length, info.BytesSize);
        // Copy pixel data into an unmanaged buffer for SKImage without pinning a GCHandle.
        using var data = SKData.CreateCopy(pixels.AsSpan(0, length));
        image = SKImage.FromPixels(info, data);
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        image?.Dispose();
        image = null;
    }
}