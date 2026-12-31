using System;
using System.Diagnostics;
using Friflo.SmGui.SkiaSharp;
using Microsoft.Maui.Controls;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

// ReSharper disable ChangeFieldTypeToSystemThreadingLock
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
    private readonly    LocalHost               localHost;
    
    public SkiaGuiView()
    {
        skiaView = new SKGLView();
        skiaView.PaintSurface += OnSkiaViewPaintSurface;
        Content = skiaView;

        Loaded      += OnLoaded;
        Unloaded    += OnUnloaded;
        SizeChanged += (_, _) => InvalidateGui();
        localHost    = new LocalHost {
            RuntimeEventHandler = new MauiEventHandler()
        };
    }
    
    public void CreateGuiApp(CreateGuiApp createGuiApp, IGuiAssets assets)
    {
        lock (paintLock) {
            if (guiBackend != null) {
                throw new InvalidOperationException("GuiApp already attached");
            }
            guiBackend  = new SkiaSharpGuiBackend(assets);
            app         = createGuiApp(new GuiContext(guiBackend, localHost));
            batch       = guiBackend.CreateBatch(localHost, SmBatch.DefaultVertexCount);
            app.SessionLoop.LocalViewInvalidated += () => InvalidateGui(true); // made problems on 60 Hz animation, so added throttling
            
            localHost.SetClientActions(new MauiClientAction(this));
            MauiInput.AttachPointerGestures(this, localHost);
        }
    }

    internal bool RaiseKey(HostKeyEventArgs e)
    {
        // Console.WriteLine($"Key: {e.Key} Character: `{e.Character}` {e.IsDown} ");
        var keyEvent = new KeyEvent { code = e.Key, isDown = e.IsDown };
        localHost.AddEvent(new SmEvent(e.IsDown ? SmEventType.KeyDown : SmEventType.KeyUp, keyEvent));
        InvalidateGui();
        return e.Handled;
    }
    
    private void OnLoaded(object? sender, EventArgs e) {
        InvalidateGui();
    }
    
    private void OnUnloaded(object? sender, EventArgs e) {
        Dispose();
    }

    private volatile bool invalidatePending;
    private          long lastPaint;
    
    internal void InvalidateGui(bool throttle = false)
    {
        if (invalidatePending) {
            return;
        }
        if (Dispatcher.IsDispatchRequired) throw new InvalidOperationException();
        invalidatePending         = true;

        if (!throttle) {
            // Console.WriteLine($"{count++} direct");
            RenderView();
        } else {
            // Console.WriteLine($"{count++} delayed");
            var elapsed = Stopwatch.GetElapsedTime(lastPaint).TotalMilliseconds;
            var delay = Math.Max(16 - elapsed, 1);
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(delay), RenderView);
        }
    }
    
    private             Color32 clearColor;
    private readonly    object  paintLock = new(); // Android renders not on main thread, lock is required 
    
    private void RenderView()
    {
        clearColor = app?.ClearValue ?? Color32.Transparent;
        if (guiBackend == null || batch == null) {
            return;
        }
        lock (paintLock) {
            using var stats = new FrameStatsScope(batch);
            localHost.NewFrame();
            var size = skiaView.CanvasSize;
            app?.RenderApp(batch, (int)size.Width, (int)size.Height);
            MauiCursor.SetMouseCursor(localHost, this);
        }
        skiaView.InvalidateSurface();
    }
    
    // Android calls this method not on main thread 
    private void OnSkiaViewPaintSurface(object? sender, SKPaintGLSurfaceEventArgs e)
    {
        invalidatePending = false;
        lastPaint = Stopwatch.GetTimestamp();
        
        var canvas = e.Surface.Canvas;
        canvas.Clear(clearColor.AsSkColor());
        
        var width  = e.Info.Width;
        var height = e.Info.Height;

        if (width <= 0 || height <= 0)
            return;

        if (guiBackend != null && batch != null) {
            lock (paintLock) {
                batch.DrawCommandList(canvas, 0, 0, width, height);
            }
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
        Loaded      -= OnLoaded;
        Unloaded    -= OnUnloaded;
    }
}