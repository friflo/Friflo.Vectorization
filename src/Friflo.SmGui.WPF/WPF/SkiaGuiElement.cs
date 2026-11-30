
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using Friflo.SmGui.SkiaSharp;
using SkiaSharp.Views.Desktop;
using SkiaSharp.Views.WPF;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WPF;

/// Annotated classes and methods must be public to enable custom <see cref="SkiaGuiElement"/> implementations.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class PublicAttribute : Attribute;


public sealed class SkiaGuiElement : SKGLElement, IDisposable
{
    public  Brush?                  Background { get; set; }
    private SkiaSharpGuiBackend?    guiBackend;
    private SkiaSharpBatch?         batch;
    private SmGuiApp?               app;
    private WpfInputKeys?           inputKeys;
    private WpfInputMouse?          inputMouse;
    private WpfIdleLoop?            idleLoop;
    private readonly bool           designMode;

    public SkiaGuiElement() {
        Focusable   = true; // support getting key events
        idleLoop    = new WpfIdleLoop(this, StepFrame);
        idleLoop.Attach();
        Loaded      += OnLoaded;
        Unloaded    += OnUnloaded;
        designMode  = DesignerProperties.GetIsInDesignMode(this);
    }
    
    private void OnLoaded(object sender, RoutedEventArgs e) {
        idleLoop?.Attach();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) {
        idleLoop?.Detach();
    }

    public void CreateGuiApp(CreateGuiApp createGuiApp, IGuiAssets assets)
    {
        if (guiBackend != null) {
            throw new InvalidOperationException("GuiApp already attached");
        }
        guiBackend  = new SkiaSharpGuiBackend(assets);
        batch       = guiBackend.CreateBatch();
        app         = createGuiApp(guiBackend);
        inputKeys   = new WpfInputKeys(this, guiBackend);
        inputMouse  = new WpfInputMouse(this, guiBackend);
        
        guiBackend.SetClientActions(new WpfClientAction(this));
    }

    private void StepFrame()
    {
        if (guiBackend == null || app == null) {
            return;
        }
        // Update pointer state, advance SmGui frame, and request visual redraw on UI thread
        inputMouse?.UpdateInput();
        InvalidateVisual();
    }
    
    protected override void OnPaintSurface(SKPaintGLSurfaceEventArgs e)
    {
        base.OnPaintSurface(e);
        if (designMode) {
            return;
        }
        var pixelWidth   = e.Info.Width;
        var pixelHeight  = e.Info.Height;
        if (pixelWidth <= 0 || pixelHeight <= 0) {
            return;
        }
        // EnsureBitmaps(pixelWidth, pixelHeight);
        
        var color = GetClearColor();
        var skCanvas = e.Surface.Canvas;
        skCanvas?.Clear(color.AsSkColor());

        if (guiBackend != null && batch != null && skCanvas != null) {
            guiBackend.NewFrame();
            app?.RenderApp(batch, pixelWidth, pixelHeight);
            batch.DrawCommandList(skCanvas, 0, 0, pixelWidth, pixelHeight);
            inputMouse?.SetMouseCursor();
        }
    }
    
    private Color32 GetClearColor() {
        if (app?.ClearValue != null) {
            return app.ClearValue.Value;
        }
        if (Background is SolidColorBrush b) {
            var c = b.Color;
            return new Color32(c.R, c.G, c.B, c.A);
        }
        return Color32.Transparent;
    }
    
    public void Dispose()
    {
        Loaded      -= OnLoaded;
        Unloaded    -= OnUnloaded;
        idleLoop?.Dispose();
        idleLoop = null;
        inputKeys?.Dispose();
        inputKeys = null;
        // uiBitmap = null;
        // skBitmap?.Dispose();
        // skBitmap = null;
    }
}

// ------------------------- obsolete drawing via WriteableBitmap -------------------------
/*

public sealed class SkiaGuiElement : FrameworkElement, IDisposable
    ...
    private SKBitmap?            skBitmap;
    private SKCanvas?            skCanvas;
    private WriteableBitmap?     uiBitmap;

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
*/

