
// ------------------------- obsolete drawing via WriteableBitmap -------------------------
/*

public sealed class SkiaGuiElement : FrameworkElement, IDisposable
{
    ...
    private SKBitmap?            skBitmap;
    private SKCanvas?            skCanvas;
    private WriteableBitmap?     uiBitmap;

    ...
    private void DrawImageBitmap_Obsolete(int pixelWidth, int pixelHeight)
    {
        // Copy BGRA8888 pixels into WPF WriteableBitmap
        uiBitmap!.Lock();
        try {
            int byteLength = pixelWidth * pixelHeight * 4;
            unsafe {
                var src = new ReadOnlySpan<byte>((void*)skBitmap!.GetPixels(), byteLength);
                var dst = new Span<byte>((void*)uiBitmap.BackBuffer, byteLength);
                src.CopyTo(dst);
            }
            uiBitmap.AddDirtyRect(new Int32Rect(0, 0, pixelWidth, pixelHeight));
        }
        finally {
            uiBitmap.Unlock();
        }
        // drawingContext.DrawImage(uiBitmap, new Rect(0, 0, ActualWidth, ActualHeight));
    }

    private void EnsureBitmaps(int width, int height)
    {
        // Recreate backing bitmaps only when control size changes
        if (skBitmap is not null && skBitmap.Width == width && skBitmap.Height == height && uiBitmap is not null) {
            return;
        }
        skBitmap?.Dispose();

        skBitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        uiBitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
    }
}
*/
