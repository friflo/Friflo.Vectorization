
// ------------------------- obsolete drawing via WriteableBitmap -------------------------
/*

public class SkiaGuiControl : Control
{
    ...
    private SKBitmap?               bitmap;
    private SKCanvas?               skCanvas;
    private Bitmap?                 gdiBitmap;

    ...

    private void DrawImageBitmap(Graphics graphics, int width, int height)
    {
        // Copy BGRA pixel buffer in a single Span.CopyTo call
        var bmpData = gdiBitmap!.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);

        try {
            int byteLength = width * height * 4;
            unsafe {
                var src = new ReadOnlySpan<byte>((void*)bitmap!.GetPixels(), byteLength);
                var dst = new Span<byte>((void*)bmpData.Scan0, byteLength);
                src.CopyTo(dst);
            }
        }
        finally {
            gdiBitmap.UnlockBits(bmpData);
        }

        graphics.DrawImageUnscaled(gdiBitmap, 0, 0);
    }

    private void EnsureBuffers(int width, int height)
    {
        // Recreate backing bitmaps only when control size changes
        if (bitmap is not null && bitmap.Width == width && bitmap.Height == height && skCanvas is not null && gdiBitmap is not null) {
            return;
        }

        skCanvas?.Dispose();
        bitmap?.Dispose();
        gdiBitmap?.Dispose();

        bitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        skCanvas = new SKCanvas(bitmap);
        gdiBitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
    }
}
*/