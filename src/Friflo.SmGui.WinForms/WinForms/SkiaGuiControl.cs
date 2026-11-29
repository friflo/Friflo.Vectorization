using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using Friflo.SmGui.SkiaSharp;
using SkiaSharp;

// ReSharper disable MergeIntoPattern
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinForms;


/// Annotated classes and methods must be public to enable custom <see cref="SkiaGuiControl"/> implementations.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class PublicAttribute : Attribute;


[Public]
public class SkiaGuiControl : Control
{
    private SkiaSharpGuiBackend?    guiBackend;
    private SkiaSharpBatch?         batch;
    private SmGuiApp?               app;
    private WinFormsInputKeys?      inputKeys;
    private WinFormsIdleLoop?       idleLoop;
    
    private SKBitmap?               bitmap;
    private SKCanvas?               skCanvas;
    private Bitmap?                 gdiBitmap;
    
    private readonly bool           isInDesignMode = LicenseManager.UsageMode == LicenseUsageMode.Designtime;

    public SkiaGuiControl() {
        idleLoop = new WinFormsIdleLoop(this, StepFrame);
    }
    
    protected override void OnCreateControl()
    {
        base.OnCreateControl();
        if (isInDesignMode) {
            return;
        }
        // Reduce flicker during repeated OnPaint repaints
        DoubleBuffered = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint , true);
    }
    
    public void CreateGuiApp(CreateGuiApp createGuiApp, IGuiAssets assets)
    {
        if (guiBackend != null) {
            throw new InvalidOperationException("GuiApp already attached");
        }
        guiBackend  = new SkiaSharpGuiBackend(assets);
        guiBackend.SetClientActions(new WinFormsClientAction(this));
        batch       = guiBackend.CreateBatch();
        app         = createGuiApp(guiBackend);

        inputKeys   = new WinFormsInputKeys(this, guiBackend);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (isInDesignMode) {
            return;
        }
        int width = Math.Max(1, ClientSize.Width);
        int height = Math.Max(1, ClientSize.Height);

        EnsureBuffers(width, height);

        if (guiBackend != null && batch != null && skCanvas != null) {
            var color = app?.ClearValue ?? Color32.Transparent;
            skCanvas.Clear(color.AsSkColor());
            guiBackend.NewFrame();
            app?.RenderApp(batch, width, height);
            
            var parent = Parent;
            if (parent != null && !parent.IsDisposed) {
                batch.DrawCommandList(skCanvas, 0, 0, width, height);
            }
        }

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

        e.Graphics.DrawImageUnscaled(gdiBitmap, 0, 0);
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

    protected override void Dispose(bool disposing) {
        if (disposing) {
            idleLoop?.Dispose();
            idleLoop = null;
            inputKeys?.Dispose();
            inputKeys = null;
            skCanvas?.Dispose();
            skCanvas = null;
            bitmap?.Dispose();
            bitmap = null;
            gdiBitmap?.Dispose();
            gdiBitmap = null;
        }
        base.Dispose(disposing);
    }
    
#region message / idle loop
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (isInDesignMode) {
            return;
        }
        idleLoop?.Attach();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        idleLoop?.Detach();
        base.OnHandleDestroyed(e);
    }

    private void StepFrame()
    {
        if (guiBackend == null || app == null) {
            return;
        }
        // Update input, advance SmGui state, and request repaint on the main thread
        WinFormsInputMouse.UpdateInput(guiBackend, this);
        // guiBackend.Update();
        WinFormsInputMouse.SetMouseCursor(guiBackend, this);
        Invalidate();
    }
#endregion
}