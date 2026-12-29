using System;
using Windows.Foundation;
using Friflo.SmGui.SkiaSharp;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using SkiaSharp;
using Uno.WinUI.Graphics2DSK;

// ReSharper disable NotAccessedField.Local
// ReSharper disable MergeIntoPattern
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Uno;

/// Annotated classes and methods must be public to enable custom <see cref="SkiaGuiControl"/> implementations.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class PublicAttribute : Attribute;


[Public]
public sealed class SkiaGuiControl : SKCanvasElement
{
    private     SkiaSharpGuiBackend?    guiBackend;
    private     SkiaSharpBatch?         batch;
    private     SmGuiApp?               app;
    private readonly LocalHost          localHost;
    private     UnoInputKeys?           inputKeys;
    private     UnoInputMouse?          inputMouse;
    //
    internal    InputCursor             Cursor  { get => ProtectedCursor; set => ProtectedCursor = value; }

    public SkiaGuiControl()
    {
        // IsHitTestVisible = true;
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent); // Background != null is required to get mouse events
        IsTabStop = true;
        AllowFocusOnInteraction = true;

        SizeChanged += OnSizeChanged;
        Loaded      += OnLoaded;
        Unloaded    += OnUnloaded;
        localHost    = new LocalHost {
            RuntimeEventHandler = new UnoEventHandler(this)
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
        app.SessionLoop.LocalViewInvalidated += InvalidateGui;
        
        localHost.SetClientActions(new UnoClientAction());
        inputKeys  = new UnoInputKeys(this, localHost);
        inputMouse = new UnoInputMouse(this, localHost);

        InvalidateGui();
    }
    
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        InvalidateGui();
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
    
    internal void InvalidateGui() {
        Invalidate();
    }

    protected override void RenderOverride(SKCanvas skCanvas, Size area)
    {
        if (area.Width <= 0 || area.Height <= 0) {
            return;
        }
        using var stats = new FrameStatsScope(batch);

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
                localHost.NewFrame();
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
    
    public new void Dispose()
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
        base.Dispose();
    }
}

