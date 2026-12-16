using System;
using System.Diagnostics;
using Friflo.SmGui.SkiaSharp;
using Microsoft.Maui.Controls;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;


// ReSharper disable RedundantExtendsListEntry
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MAUI;

/// Annotated classes and methods must be public to enable custom <see cref="SkiaGuiView"/> implementations.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class PublicAttribute : Attribute;


[Public]
public sealed class SkiaGuiView : ContentView
{
    internal readonly   SKGLView                skiaView;
    private             SkiaSharpGuiBackend?    guiBackend;
    private             SkiaSharpBatch?         batch;
    private             SmGuiApp?               app;
    
    public SkiaGuiView()
    {
        skiaView = new SKGLView();
        skiaView.PaintSurface += OnSkiaViewPaintSurface;
        Content = skiaView;

        Unloaded        += OnUnloaded;
    }
    
    public void CreateGuiApp(CreateGuiApp createGuiApp, IGuiAssets assets)
    {
        if (guiBackend != null) {
            throw new InvalidOperationException("GuiApp already attached");
        }
        guiBackend  = new SkiaSharpGuiBackend(assets) {
            RuntimeEventHandler = new MauiEventHandler()
        };
        batch       = guiBackend.CreateBatch();
        app         = createGuiApp(guiBackend);
        app.SessionLoop.LocalViewInvalidated += () => InvalidateGui(true); // made problems on 60 Hz animation, so added throttling
        
        guiBackend.SetClientActions(new MauiClientAction(this));
    }

    protected override void OnHandlerChanged() {
        base.OnHandlerChanged();
        if (Handler == null || guiBackend == null) return;
        MauiInput.AttachPointerGestures(this, guiBackend);
    }

    internal bool RaiseKey(HostKeyEventArgs e)
    {
        // Console.WriteLine($"Key: {e.Key} Character: `{e.Character}` {e.IsDown} ");
        var keyEvent = new KeyEvent { code = e.Key, isDown = e.IsDown };
        guiBackend?.AddEvent(new SmEvent(e.IsDown ? SmEventType.KeyDown : SmEventType.KeyUp, keyEvent));
        InvalidateGui();
        return e.Handled;
    }
    
    private void OnUnloaded(object? sender, EventArgs e) {
        Dispose();
    }

    private bool invalidatePending;
    private long lastPaint;
    
    internal void InvalidateGui(bool throttle = false)
    {
        if (invalidatePending) {
            return;
        }
        if (Dispatcher.IsDispatchRequired) throw new InvalidOperationException();
        invalidatePending         = true;

        if (!throttle) {
            // Console.WriteLine($"{count++} direct");
            skiaView.InvalidateSurface();
        } else {
            // Console.WriteLine($"{count++} delayed");
            var elapsed = Stopwatch.GetElapsedTime(lastPaint).TotalMilliseconds;
            var delay = Math.Max(16 - elapsed, 1);
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(delay), skiaView.InvalidateSurface);
        }
    }

    private void OnSkiaViewPaintSurface(object? sender, SKPaintGLSurfaceEventArgs e)
    {
        invalidatePending = false;
        lastPaint = Stopwatch.GetTimestamp();
        var canvas = e.Surface.Canvas;
        var color = app?.ClearValue ?? Color32.Transparent;
        canvas.Clear(color.AsSkColor());
        
        var width = e.Info.Width;
        var height = e.Info.Height;

        if (width <= 0 || height <= 0)
            return;

        if (guiBackend != null && batch != null) {
            using var stats = new FrameStatsScope(batch);
            guiBackend.NewFrame();
            app?.RenderApp(batch, width, height);
            batch.DrawCommandList(canvas, 0, 0, width, height);
            MauiCursor.SetMouseCursor(guiBackend, this);
        }
    }
    
    private void Dispose()
    {
        app?.Shutdown();
        app = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
        // renderTimer?.Stop();
        // renderTimer = null;
    }
}