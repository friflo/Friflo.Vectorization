
// ------------------------- obsolete drawing via WriteableBitmap -------------------------
/*
class SkiaGuiControl
{
    ...
    private readonly    Image                   uiImage = new() { Stretch = Stretch.Fill };
    private             SKBitmap?               skBitmap;
    private             SKCanvas?               skCanvas;
    private             WriteableBitmap?        uiBitmap;
    private             Stream?                 dstStream;

    private             int                     pixelWidth;
    private             int                     pixelHeight;

    ...

    private void CopyBitmap() {
        // Copy SKBitmap pixels directly to the cached stream
        IntPtr srcPtr = skBitmap.GetPixels();
        unsafe {
            var srcSpan = new ReadOnlySpan<byte>(srcPtr.ToPointer(), skBitmap.ByteCount);
            dstStream.Position = 0;
            dstStream.Write(srcSpan);
        }
        uiBitmap.Invalidate();
    }

    private void EnsureSurfaces(int width, int height)
    {
        if (width == pixelWidth && height == pixelHeight && skBitmap != null && uiBitmap != null && dstStream != null) {
            return;
        }

        pixelWidth = width;
        pixelHeight = height;

        dstStream?.Dispose();
        dstStream = null;
        skCanvas?.Dispose();
        skBitmap?.Dispose();

        // Allocate reusable SKBitmap, SKCanvas, and pixel buffer on the UI thread
        skBitmap = new SKBitmap(pixelWidth, pixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
        skCanvas = new SKCanvas(skBitmap);

        uiBitmap = new WriteableBitmap(pixelWidth, pixelHeight);
        // Cache the stream once per WriteableBitmap to avoid per-frame wrapper allocations
        dstStream = uiBitmap.PixelBuffer.AsStream();
        uiImage.Source = uiBitmap;
    }
}
*/