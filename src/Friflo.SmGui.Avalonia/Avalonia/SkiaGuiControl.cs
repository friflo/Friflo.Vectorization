// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Avalonia;
using Avalonia.Controls;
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
    private             AvaloniaInputMouse?     inputMouse;
    private             AvaloniaInputKeys?      inputKeys;
    private             AvaloniaIdleLoop?       idleLoop;
    private readonly    object                  batchLock = new();
    private readonly    SkiaDrawOperation       drawOperation;
    private             Rect                    canvasBounds;
    private             double                  canvasScale;
    private             SKColor                 clearColor;
    
    internal            Rect                    CanvasBounds    => canvasBounds;
    internal            double                  CanvasScale     => canvasScale;
    
    public SkiaGuiControl() {
        Focusable = true;
        idleLoop = new AvaloniaIdleLoop(this, InvalidateControl);
        drawOperation = new SkiaDrawOperation(this);
        AttachedToVisualTree    += (_, _) => idleLoop?.Attach();
        DetachedFromVisualTree  += (_, _) => idleLoop?.Detach();
    }
    
    private void InvalidateControl() {
        InvalidateVisual();
    }
    
    public void CreateGuiApp(CreateGuiApp createGuiApp, IGuiAssets assets)
    {
        if (guiBackend != null) {
            throw new InvalidOperationException("GuiApp already attached");
        }
        guiBackend  = new SkiaSharpGuiBackend(assets);
        lock (batchLock) {
            skiaBatch = guiBackend.CreateBatch();
        }
        app         = createGuiApp(guiBackend);
        
        inputMouse  = new AvaloniaInputMouse(this, guiBackend);
        inputKeys   = new AvaloniaInputKeys(this, guiBackend);

        guiBackend.SetClientActions(new AvaloniaClientAction(this));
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
        if (guiBackend != null && batch != null) {
            guiBackend.NewFrame();
            lock (batchLock) {
                app?.RenderApp(batch, (int)canvasBounds.Width, (int)canvasBounds.Height);
            }
            inputMouse?.SetMouseCursor();
        }
        context.Custom(drawOperation);
    }
    
    private readonly SKPaint clearPaint = new() { BlendMode = SKBlendMode.Src, IsAntialias = false };

    /// called by <see cref="SkiaDrawOperation.Render(ImmediateDrawingContext)"/>
    internal void RenderCanvas(SKCanvas skCanvas)
    {
        var clearRect = new SKRect(0, 0, (int)canvasBounds.Width, (int)canvasBounds.Height);
        clearPaint.Color = clearColor;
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

    public void Dispose()
    {
        clearPaint.Dispose();
        idleLoop?.Dispose();
        idleLoop = null;
        inputKeys?.Dispose();
        inputKeys = null;
        inputMouse?.Dispose();
        inputMouse= null;
    }
}

// ------------------------- obsolete drawing via WriteableBitmap -------------------------
/*
    private SKBitmap?               skBitmap;
    private SKCanvas?               skCanvas;
    private WriteableBitmap?        uiBitmap;


    private void EnsureBitmaps(int width, int height)
    {
        if (skBitmap is not null && skBitmap.Width == width && skBitmap.Height == height && skCanvas is not null && uiBitmap is not null) {
            return;
        }

        uiBitmap?.Dispose();
        skCanvas?.Dispose();
        skBitmap?.Dispose();

        skBitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        skCanvas = new SKCanvas(skBitmap);
        uiBitmap = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
    }

    private static void CopyPixelsToWriteableBitmap(SKBitmap source, WriteableBitmap target)
    {
        // Copy raw BGRA8888 pixels via Marshal.Copy without unsafe pointers.
        using var locked = target.Lock();
        var srcPtr = source.GetPixels();
        var dstPtr = locked.Address;
        var srcRowBytes = source.RowBytes;
        var dstRowBytes = locked.RowBytes;
        var height = source.Height;

        if (srcRowBytes == dstRowBytes) {
            var totalBytes = srcRowBytes * height;
            var buffer = new byte[totalBytes];
            Marshal.Copy(srcPtr, buffer, 0, totalBytes);
            Marshal.Copy(buffer, 0, dstPtr, totalBytes);
            return;
        }

        var rowBuffer = new byte[Math.Min(srcRowBytes, dstRowBytes)];
        for (var y = 0; y < height; y++) {
            Marshal.Copy(srcPtr + y * srcRowBytes, rowBuffer, 0, rowBuffer.Length);
            Marshal.Copy(rowBuffer, 0, dstPtr + y * dstRowBytes, rowBuffer.Length);
        }
    }
    
    public override void Render(DrawingContext context)
    {
        ...
        // EnsureBitmaps(pixelWidth, pixelHeight);
        ...
        // CopyPixelsToWriteableBitmap(skBitmap!, uiBitmap!);
        // context.DrawImage(uiBitmap!, new Rect(0, 0, uiBitmap!.PixelSize.Width, uiBitmap.PixelSize.Height), bounds);
    }

*/