

// ------------------------- obsolete drawing via WriteableBitmap -------------------------
/*
class SkiaGuiControl {
    ...
    private SKBitmap?               skBitmap;
    private SKCanvas?               skCanvas;
    private WriteableBitmap?        uiBitmap;

    ...

    private void EnsureBitmaps(int width, int height)
    {
        if (skBitmap is not null && skBitmap.Width == width && skBitmap.Height == height && skCanvas is not null && uiBitmap is not null) {
            return;
        }

        uiBitmap?.Dispose();
        skCanvas?.Dispose();
        skBitmap?.Dispose();

        skBitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        skCanvas = new SKCanvas(skBitmap);
        uiBitmap = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
    }

    private static void CopyPixelsToWriteableBitmap(SKBitmap source, WriteableBitmap target)
    {
        // Copy raw BGRA8888 pixels via Marshal.Copy without unsafe pointers.
        using var locked = target.Lock();
        var srcPtr = source.GetPixels();
        var dstPtr = locked.Address;
        var srcRowBytes = source.RowBytes;
        var dstRowBytes = locked.RowBytes;
        var height = source.Height;

        if (srcRowBytes == dstRowBytes) {
            var totalBytes = srcRowBytes * height;
            var buffer = new byte[totalBytes];
            Marshal.Copy(srcPtr, buffer, 0, totalBytes);
            Marshal.Copy(buffer, 0, dstPtr, totalBytes);
            return;
        }

        var rowBuffer = new byte[Math.Min(srcRowBytes, dstRowBytes)];
        for (var y = 0; y < height; y++) {
            Marshal.Copy(srcPtr + y * srcRowBytes, rowBuffer, 0, rowBuffer.Length);
            Marshal.Copy(rowBuffer, 0, dstPtr + y * dstRowBytes, rowBuffer.Length);
        }
    }
    
    public override void Render(DrawingContext context)
    {
        ...
        // EnsureBitmaps(pixelWidth, pixelHeight);
        ...
        // CopyPixelsToWriteableBitmap(skBitmap!, uiBitmap!);
        // context.DrawImage(uiBitmap!, new Rect(0, 0, uiBitmap!.PixelSize.Width, uiBitmap.PixelSize.Height), bounds);
    }
}
*/