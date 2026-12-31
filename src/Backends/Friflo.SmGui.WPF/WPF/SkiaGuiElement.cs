// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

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


public sealed class SkiaGuiElement : SKGLElement
{
    public  Brush?                  Background { get; set; }
    private SkiaSharpGuiBackend?    guiBackend;
    private SkiaSharpBatch?         batch;
    private SmGuiApp?               app;
    private readonly LocalHost      localHost;
    private WpfInputKeys?           inputKeys;
    private WpfInputMouse?          inputMouse;
    private WpfIdleLoop?            idleLoop;
    private readonly bool           designMode;

    public SkiaGuiElement() {
        Focusable   = true; // support getting key events
        // idleLoop    = new WpfIdleLoop(this);
        // idleLoop.Attach();
        Loaded      += OnLoaded;
        Unloaded    += OnUnloaded;
        designMode  = DesignerProperties.GetIsInDesignMode(this);
        localHost = new LocalHost {
            RuntimeEventHandler = new WpfEventHandler()
        };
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
        app         = createGuiApp(new GuiContext(guiBackend, localHost));
        batch       = guiBackend.CreateBatch(localHost, SmBatch.DefaultVertexCount);
        inputKeys   = new WpfInputKeys(this, localHost);
        inputMouse  = new WpfInputMouse(this, localHost);
        app.SessionLoop.LocalViewInvalidated += InvalidateGui;
        localHost.SetClientActions(new WpfClientAction(this));
    }

    internal void OnIdle()
    {
        app?.SessionLoop.IterateSessions();
        // InvalidateVisual(); // renders with max FPS
    }
    
    internal void InvalidateGui() {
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
        using var stats = new FrameStatsScope(batch);
        
        var color = GetClearColor();
        var skCanvas = e.Surface.Canvas;
        skCanvas.Clear(color.AsSkColor());

        if (guiBackend != null && batch != null) {
            localHost.NewFrame();
            app?.RenderApp(batch, pixelWidth, pixelHeight);
            inputMouse?.SetMouseCursor();
            batch.DrawCommandList(skCanvas, 0, 0, pixelWidth, pixelHeight);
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
        Loaded      -= OnLoaded;
        Unloaded    -= OnUnloaded;
        app?.Shutdown();
        app = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
        idleLoop?.Dispose();
        idleLoop = null;
        inputKeys?.Dispose();
        inputKeys = null;
        inputMouse?.Dispose();
        inputMouse = null;
        base.Dispose();
    }
}


