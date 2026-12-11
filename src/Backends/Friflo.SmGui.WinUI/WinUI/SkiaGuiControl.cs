

using System;
using Friflo.SmGui.SkiaSharp;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using SkiaSharp.Views.Windows;


// ReSharper disable NotAccessedField.Local
// ReSharper disable MergeIntoPattern
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinUI;

/// Annotated classes and methods must be public to enable custom <see cref="SkiaGuiControl"/> implementations.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class PublicAttribute : Attribute;


[Public]
public sealed class SkiaGuiControl : SKSwapChainPanel
{
    public  new Brush                   Background { get; set; }
    private     SkiaSharpGuiBackend?    guiBackend;
    private     SkiaSharpBatch?         batch;
    private     SmGuiApp?               app;
    private     WinUiInputKeys?         inputKeys;
    private     WinUiInputMouse?        inputMouse;
    //
    internal    InputCursor             Cursor  { get => ProtectedCursor; set => ProtectedCursor = value; }

    public SkiaGuiControl()
    {
        // IsHitTestVisible = true;
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent); // Background != null is required to get mouse events   todo
        IsTabStop = true;
        AllowFocusOnInteraction = true;

        PaintSurface += PaintGuiSurface;
        SizeChanged  += OnSizeChanged;
        Loaded       += OnLoaded;
        Unloaded     += OnUnloaded;
    }
    
    public void CreateGuiApp(CreateGuiApp createGuiApp, IGuiAssets assets)
    {
        if (guiBackend != null) {
            throw new InvalidOperationException("GuiApp already attached");
        }
        guiBackend = new SkiaSharpGuiBackend(assets);
        batch      = guiBackend.CreateBatch();
        app        = createGuiApp(guiBackend);
        
        guiBackend.SetClientActions(new WinUiClientAction(this));
        inputKeys  = new WinUiInputKeys(this, guiBackend);
        inputMouse = new WinUiInputMouse(this, guiBackend);

        InvalidateCanvas();
    }
    
    private void InvalidateCanvas() {
        // Call Invalidate() or InvalidateSurface() depending on SkiaSharp.Views.WinUI version.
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
        Dispose();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Width > 0 && e.NewSize.Height > 0) {
            InvalidateCanvas();
        }
    }

    private void OnRendering(object? sender, object e)
    {
        // Ensure XamlRoot is attached before scheduling continuous redraws.
        if (XamlRoot != null && ActualWidth > 0 && ActualHeight > 0) {
            InvalidateCanvas();
        }
    }

    private void PaintGuiSurface(object? sender, SKPaintGLSurfaceEventArgs  e)
    {
        int pixelWidth  = e.Info.Width;
        int pixelHeight = e.Info.Height;
        if (pixelWidth <= 0 || pixelHeight <= 0) {
            return;
        }
        using var stats = new FrameStatsScope(batch);

        var skCanvas = e.Surface.Canvas;
        var color    = GetClearColor().AsSkColor();
        skCanvas.Clear(color);

        if (guiBackend != null && batch != null) {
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
        app?.Shutdown();
        app = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
        inputKeys?.Dispose();
        inputKeys = null;
        inputMouse?.Dispose();
        inputMouse = null;
    }
}
















