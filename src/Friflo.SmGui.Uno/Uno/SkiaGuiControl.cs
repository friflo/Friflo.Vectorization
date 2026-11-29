using System;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using Friflo.SmGui.SkiaSharp;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using SkiaSharp;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Uno;

/// Annotated classes and methods must be public to enable custom <see cref="SkiaGuiControl"/> implementations.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class PublicAttribute : Attribute;


[Public]
public sealed class SkiaGuiControl : ContentControl, IDisposable
{
    private             SkiaSharpGuiBackend?    guiBackend;
    private             SkiaSharpBatch?         batch;
    private             SmGuiApp?               app;
    private             UnoInputKeys?           inputKeys;
    private             UnoInputMouse?          inputMouse;
    //
    private readonly    Image                   uiImage = new() { Stretch = Stretch.Fill };
    private             SKBitmap?               skBitmap;
    private             SKCanvas?               skCanvas;
    private             WriteableBitmap?        uiBitmap;
    private             Stream?                 dstStream;
    private             int                     pixelWidth;
    private             int                     pixelHeight;
    
    internal            InputCursor             Cursor  { get => ProtectedCursor; set => ProtectedCursor = value; }

    public SkiaGuiControl()
    {
        // Attach Image directly as content instead of using a ControlTemplate
        Content     = uiImage;
        SizeChanged += OnSizeChanged;
        Loaded      += OnLoaded;
        Unloaded    += OnUnloaded;
    }
    
    public void CreateGuiApp(CreateGuiApp createGuiApp, IGuiAssets assets)
    {
        if (guiBackend != null) {
            throw new InvalidOperationException("GuiApp already attached");
        }
        guiBackend  = new SkiaSharpGuiBackend(assets);
        batch       = guiBackend.CreateBatch();
        app         = createGuiApp(guiBackend);
        
        inputKeys   = new UnoInputKeys(this, guiBackend);
        inputMouse  = new UnoInputMouse(this, guiBackend);
        // UnoInput.AttachPointerGestures(canvasView, guiBackend);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering += OnRendering;
        RenderBatch();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        EnsureSurfaces((int)Math.Max(1, e.NewSize.Width), (int)Math.Max(1, e.NewSize.Height));
        RenderBatch();
    }

    private void OnRendering(object? sender, object e)
    {
        RenderBatch();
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

    private void RenderBatch()
    {
        if (skCanvas == null || skBitmap == null || uiBitmap == null || dstStream == null) {
            return;
        }
        var color = app?.ClearValue ?? Color32.Transparent;
        skCanvas.Clear(color.AsSkColor());
        
        if (guiBackend != null && batch != null) {
            guiBackend.NewFrame();
            app?.RenderApp(batch, pixelWidth, pixelHeight);
            batch.DrawCommandList(skCanvas, 0, 0, pixelWidth, pixelHeight);
            UnoInputMouse.SetMouseCursor(guiBackend, this);
        }

        // Copy SKBitmap pixels directly to the cached stream
        IntPtr srcPtr = skBitmap.GetPixels();
        unsafe {
            var srcSpan = new ReadOnlySpan<byte>(srcPtr.ToPointer(), skBitmap.ByteCount);
            dstStream.Position = 0;
            dstStream.Write(srcSpan);
        }
        uiBitmap.Invalidate();
    }

    public void Dispose()
    {
        SizeChanged -= OnSizeChanged;
        Loaded      -= OnLoaded;
        Unloaded    -= OnUnloaded;
        CompositionTarget.Rendering -= OnRendering;

        inputMouse?.Dispose();
        inputMouse = null;
        inputKeys?.Dispose();
        inputKeys = null;
        dstStream?.Dispose();
        dstStream = null;
        skCanvas?.Dispose();
        skBitmap?.Dispose();
        uiBitmap = null;
    }
}