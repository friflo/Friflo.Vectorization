// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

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
    private readonly LocalHost      localHost;
    private WinFormsInputKeys?      inputKeys;
    private WinFormsInputMouse?     inputMouse;
    private WinFormsIdleLoop?       idleLoop;
    
    private readonly bool           isInDesignMode = LicenseManager.UsageMode == LicenseUsageMode.Designtime;

    public SkiaGuiControl() {
        // idleLoop = new WinFormsIdleLoop(this);
        localHost = new LocalHost {
            RuntimeEventHandler = new WinFormsEventHandler(this)
        };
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
        app         = createGuiApp(new GuiContext(guiBackend, localHost));
        localHost.SetClientActions(new WinFormsClientAction(this));
        batch       = guiBackend.CreateBatch(localHost, SmBatch.DefaultVertexCount);
        app.SessionLoop.LocalViewInvalidated += InvalidateGui;

        inputKeys   = new WinFormsInputKeys(this, localHost);
        inputMouse  = new WinFormsInputMouse(this, localHost);
    }
    
    internal void InvalidateGui() {
        Invalidate();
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
            using var stats = new FrameStatsScope(batch);
            localHost.NewFrame();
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

    internal void OnIdle()
    {
        app?.SessionLoop.IterateSessions();
        // Invalidate();  // renders with max FPS
    }
#endregion
}

