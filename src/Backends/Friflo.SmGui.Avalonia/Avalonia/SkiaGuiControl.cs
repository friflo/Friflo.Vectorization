// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Friflo.SmGui.SkiaSharp;
using SkiaSharp;

// ReSharper disable ConvertToAutoPropertyWithPrivateSetter
// ReSharper disable EmptyConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Avalonia;

/// Annotated classes and methods must be public to enable custom <see cref="SkiaGuiControl"/> implementations.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class PublicAttribute : Attribute;


[Public]
public sealed class SkiaGuiControl : Control, IDisposable
{
    public              IBrush?                 Background { get; set; }
    private             SkiaSharpGuiBackend?    guiBackend;
    private             SkiaSharpBatch?         skiaBatch;
    private             SmGuiApp?               app;
    private readonly    LocalHost               localHost;
    private             AvaloniaInputMouse?     inputMouse;
    private             AvaloniaInputKeys?      inputKeys;
    private             AvaloniaIdleLoop?       idleLoop;
    private readonly    object                  batchLock = new();
    private readonly    SkiaDrawOperation       drawOperation;
    private             Rect                    canvasBounds;
    private             double                  canvasScale;
    private             SKColor                 clearColor;
    private             SKPaint?                clearPaint;
    
    internal            Rect                    CanvasBounds    => canvasBounds;
    internal            double                  CanvasScale     => canvasScale;
    
    public SkiaGuiControl() {
        Focusable       = true;
        idleLoop        = new AvaloniaIdleLoop(this);
        drawOperation   = new SkiaDrawOperation(this);
        clearPaint      = new SKPaint() { BlendMode = SKBlendMode.Src, IsAntialias = false };

        AttachedToVisualTree    += (_, _) => idleLoop?.Attach();
        DetachedFromVisualTree  += (_, _) => idleLoop?.Detach();
        localHost = new LocalHost {
            RuntimeEventHandler = new AvaloniaEventHandler()
        };
    }
    
    internal void OnIdle() {
        InvalidateVisual();
    }
    
    public void CreateGuiApp(CreateGuiApp createGuiApp, IGuiAssets assets)
    {
        if (guiBackend != null) {
            throw new InvalidOperationException("GuiApp already attached");
        }
        guiBackend  = new SkiaSharpGuiBackend(assets);
        app         = createGuiApp(new GuiContext(guiBackend, localHost));
        lock (batchLock) {
            skiaBatch = guiBackend.CreateBatch(localHost, SmBatch.DefaultVertexCount);
        }
        app.SessionLoop.LocalViewInvalidated += InvalidateGui;
        
        inputMouse  = new AvaloniaInputMouse(this, localHost);
        inputKeys   = new AvaloniaInputKeys(this, localHost);

        localHost.SetClientActions(new AvaloniaClientAction(this));
    }
    
    internal void InvalidateGui() {
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (Bounds.Width <= 0 || Bounds.Height <= 0) {
            return;
        }
        
        clearColor      = GetClearColor().AsSkColor();
        canvasScale     = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
        canvasBounds    = new Rect(0, 0, Math.Max(1, Math.Round(Bounds.Width   * canvasScale)),
                                         Math.Max(1, Math.Round(Bounds.Height  * canvasScale)));
        
        var batch = skiaBatch;
        using var stats = new FrameStatsScope(batch);
        if (guiBackend != null && batch != null) {
            localHost.NewFrame();
            lock (batchLock) {
                app?.RenderApp(batch, (int)canvasBounds.Width, (int)canvasBounds.Height);
            }
            inputMouse?.SetMouseCursor();
        }
        context.Custom(drawOperation);
    }

    /// called by <see cref="SkiaDrawOperation.Render(ImmediateDrawingContext)"/>
    internal void RenderCanvas(SKCanvas skCanvas)
    {
        var clearRect = new SKRect(0, 0, (int)canvasBounds.Width, (int)canvasBounds.Height);
        clearPaint?.Color = clearColor;
        skCanvas.DrawRect(clearRect, clearPaint);
        
        skCanvas.Scale((float)(1.0 / canvasScale));
        
        var batch = skiaBatch;
        if (batch != null) {
            lock (batchLock) {
                batch.DrawCommandList(skCanvas, 0, 0, (int)canvasBounds.Width, (int)canvasBounds.Height);
            }
        }
    }
    
    private Color32 GetClearColor()
    {
        if (app?.ClearValue != null) {
            return app.ClearValue.Value;
        }
        if (Background is ISolidColorBrush b) {
            var c = b.Color;
            return new Color32(c.R, c.G, c.B, c.A);
        }
        return Color32.Transparent;
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        Dispose();
        base.OnUnloaded(e);
    }
    
    public void Dispose()
    {
        app?.Shutdown();
        app = null;
        skiaBatch?.Dispose();
        skiaBatch = null;
        guiBackend?.Dispose();
        guiBackend = null;
        idleLoop?.Dispose();
        idleLoop = null;
        inputKeys?.Dispose();
        inputKeys = null;
        inputMouse?.Dispose();
        inputMouse= null;
        clearPaint?.Dispose();
        clearPaint = null;
    }
}

