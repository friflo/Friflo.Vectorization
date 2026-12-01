using System;
using System.ComponentModel;
using Friflo.SmGui.SkiaSharp;
using SkiaSharp;
using SkiaSharp.Views.Desktop;

// ReSharper disable RedundantJumpStatement
// ReSharper disable MergeIntoPattern
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinForms;


/// Annotated classes and methods must be public to enable custom <see cref="SkiaGuiControl"/> implementations.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class PublicAttribute : Attribute;


[Public]
public class SkiaGuiControl : SKGLControl
{
    private SkiaSharpGuiBackend?    guiBackend;
    private SkiaSharpBatch?         batch;
    private SmGuiApp?               app;
    private WinFormsInputKeys?      inputKeys;
    private WinFormsInputMouse?     inputMouse;
    private WinFormsIdleLoop?       idleLoop;
    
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
        // classic Skia rendering via GDI
        // DoubleBuffered = true; // Reduce flicker during repeated OnPaint repaints. Used for classic GDI
        // NOTE! Don't use for GL (GPU) rendering - it will flicker and degrade performance hard by using internal SKBitmap's
        // SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint , true);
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
        inputMouse  = new WinFormsInputMouse(this, guiBackend);
    }
    
    private  SKPaint? clearPaint; // create on demand, otherwise Forms Designer fails to open with an exception

    protected override void OnPaintSurface(SKPaintGLSurfaceEventArgs e)
    {
        base.OnPaintSurface(e);
        if (isInDesignMode) {
            return;
        }
        clearPaint ??= new SKPaint { BlendMode = SKBlendMode.Src, IsAntialias = false };
        int width = Math.Max(1, ClientSize.Width);
        int height = Math.Max(1, ClientSize.Height);

        // EnsureBuffers(width, height);
        var skCanvas = e.Surface.Canvas;
        if (skCanvas == null) {
            return;
        }
        var clearRect = new SKRect(0, 0, width, height);
        clearPaint.Color = GetClearColor().AsSkColor();
        skCanvas.DrawRect(clearRect, clearPaint);
        
        if (guiBackend != null && batch != null) {
            guiBackend.NewFrame();
            app?.RenderApp(batch, width, height);
            inputMouse?.SetMouseCursor();
            var parent = Parent;
            if (parent != null && !parent.IsDisposed) {
                batch.DrawCommandList(skCanvas, 0, 0, width, height);
            }
        }
    }
    
    private Color32 GetClearColor() {
        if (app?.ClearValue != null) {
            return app.ClearValue.Value;
        }
        var c = BackColor;
        return new Color32(c.R, c.G, c.B, c.A);
    }

    protected override void Dispose(bool disposing) {
        if (disposing) {
            idleLoop?.Dispose();
            idleLoop = null;
            inputKeys?.Dispose();
            inputKeys = null;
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
        Invalidate();
    }
#endregion
}

// ------------------------- obsolete drawing via WriteableBitmap -------------------------
/*

public class SkiaGuiControl : Control
    ...
    private SKBitmap?               bitmap;
    private SKCanvas?               skCanvas;
    private Bitmap?                 gdiBitmap;
  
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
*/