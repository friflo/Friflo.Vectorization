using System;
using Windows.Foundation;
using Friflo.SmGui.SkiaSharp;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using SkiaSharp;
using Uno.WinUI.Graphics2DSK;

// ReSharper disable MergeIntoPattern
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Uno;

/// Annotated classes and methods must be public to enable custom <see cref="SkiaGuiControl"/> implementations.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class PublicAttribute : Attribute;


[Public]
public sealed class SkiaGuiControl : SKCanvasElement, IDisposable
{
    private             SkiaSharpGuiBackend?    guiBackend;
    private             SkiaSharpBatch?         batch;
    private             SmGuiApp?               app;
    private             UnoInputKeys?           inputKeys;
    private             UnoInputMouse?          inputMouse;
    //
    internal            InputCursor             Cursor  { get => ProtectedCursor; set => ProtectedCursor = value; }

    public SkiaGuiControl()
    {
        // IsHitTestVisible = true;
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent); // Background != null is required to get mouse events
        IsTabStop = true;
        AllowFocusOnInteraction = true;

        SizeChanged += OnSizeChanged;
        Loaded      += OnLoaded;
        Unloaded    += OnUnloaded;
    }
    
    public void CreateGuiApp(CreateGuiApp createGuiApp, IGuiAssets assets)
    {
        if (guiBackend != null) {
            throw new InvalidOperationException("GuiApp already attached");
        }
        guiBackend = new SkiaSharpGuiBackend(assets);
        batch      = guiBackend.CreateBatch();
        app        = createGuiApp(guiBackend);

        inputKeys  = new UnoInputKeys(this, guiBackend);
        inputMouse = new UnoInputMouse(this, guiBackend);

        InvalidateCanvas();
    }
    
    private void InvalidateCanvas() {
        Invalidate();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering += OnRendering;
        InvalidateCanvas();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Width > 0 && e.NewSize.Height > 0) {
            InvalidateCanvas();
        }
    }

    private void OnRendering(object? sender, object e)
    {
        if (ActualWidth > 0 && ActualHeight > 0) {
            InvalidateCanvas();
        }
    }

    protected override void RenderOverride(SKCanvas skCanvas, Size area)
    {
        if (area.Width <= 0 || area.Height <= 0) {
            return;
        }

        double scale       = XamlRoot?.RasterizationScale ?? 1.0;
        int pixelWidth     = Math.Max(1, (int)Math.Ceiling(area.Width * scale));
        int pixelHeight    = Math.Max(1, (int)Math.Ceiling(area.Height * scale));

        skCanvas.Save();
        try {
            // Map logical area bounds to physical pixels when DPI scaling is active.
            if (scale > 0 && Math.Abs(scale - 1.0) > 0.0001) {
                skCanvas.Scale((float)(1.0 / scale));
            }
            
            var color = GetClearColor().AsSkColor();
            skCanvas.Clear(color);

            if (guiBackend != null && batch != null) {
                guiBackend.NewFrame();
                app?.RenderApp(batch, pixelWidth, pixelHeight);
                batch.DrawCommandList(skCanvas, 0, 0, pixelWidth, pixelHeight);
                inputMouse?.SetMouseCursor();
            }
        }
        finally {
            skCanvas.Restore();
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
        SizeChanged                 -= OnSizeChanged;
        Loaded                      -= OnLoaded;
        Unloaded                    -= OnUnloaded;
        CompositionTarget.Rendering -= OnRendering;

        inputMouse?.Dispose();
        inputMouse = null;
        inputKeys?.Dispose();
        inputKeys  = null;
    }
}

// ------------------------- obsolete drawing via WriteableBitmap -------------------------
/*

    private readonly    Image                   uiImage = new() { Stretch = Stretch.Fill };
    private             SKBitmap?               skBitmap;
    private             SKCanvas?               skCanvas;
    private             WriteableBitmap?        uiBitmap;
    private             Stream?                 dstStream;
    
    private             int                     pixelWidth;
    private             int                     pixelHeight;

    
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

*/