using System;
using Friflo.SmGui.Session;
using Friflo.SmGui.SkiaSharp;
using Microsoft.UI.Dispatching;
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
    private readonly LocalHost          localHost;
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
        localHost     = new LocalHost {
            RuntimeEventHandler = new WinUiEventHandler(this)
        };
    }
    
    public void CreateGuiApp(CreateGuiApp createGuiApp, IGuiAssets assets)
    {
        if (guiBackend != null) {
            throw new InvalidOperationException("GuiApp already attached");
        }
        guiBackend = new SkiaSharpGuiBackend(assets);
        app        = createGuiApp(new GuiContext(guiBackend, localHost));
        batch      = guiBackend.CreateBatch(localHost, SmBatch.DefaultVertexCount);
        app.SessionLoop.LocalViewInvalidated += () => InvalidateGui(true);
        
        localHost.SetClientActions(new WinUiClientAction());
        inputKeys  = new WinUiInputKeys(this, localHost);
        inputMouse = new WinUiInputMouse(this, localHost);

        // InvalidateGui();
    }
    
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // InvalidateGui();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Dispose();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Width > 0 && e.NewSize.Height > 0) {
            InvalidateGui();
        }
    }
    
    private bool invalidatePending;
    
    /// <summary>
    /// NOTE! <br/>
    /// <see cref="AngleSwapChainPanel.Invalidate()"/> renders directly. Not really an invalidation.<br/>
    /// Must enqueue with low priority when throttling. Otherwise, <see cref="SmSessionLoop.LocalViewInvalidated"/> freeze the whole UI.
    /// </summary> 
    internal void InvalidateGui(bool throttle = false)
    {
        if (invalidatePending) {
            return;
        }
        invalidatePending = true;

        if (!throttle) {
            Invalidate();
        } else {
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, Invalidate);
        }
    }

    private void PaintGuiSurface(object? sender, SKPaintGLSurfaceEventArgs  e)
    {
        invalidatePending = false;
        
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
            localHost.NewFrame();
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
















