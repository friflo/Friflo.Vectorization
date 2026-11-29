using System;
using System.IO;
using System.Runtime.InteropServices;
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
    private             byte[]?                 pixelBuffer;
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
        RenderCircle();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        EnsureSurfaces((int)Math.Max(1, e.NewSize.Width), (int)Math.Max(1, e.NewSize.Height));
        RenderCircle();
    }

    private void OnRendering(object? sender, object e)
    {
        RenderCircle();
    }

    private void EnsureSurfaces(int width, int height)
    {
        if (width == pixelWidth && height == pixelHeight && skBitmap != null && uiBitmap != null) {
            return;
        }

        pixelWidth = width;
        pixelHeight = height;

        skCanvas?.Dispose();
        skBitmap?.Dispose();

        // Allocate reusable SKBitmap and SKCanvas on the UI thread
        skBitmap = new SKBitmap(pixelWidth, pixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
        skCanvas = new SKCanvas(skBitmap);
        pixelBuffer = new byte[pixelWidth * pixelHeight * 4];

        uiBitmap = new WriteableBitmap(pixelWidth, pixelHeight);
        uiImage.Source = uiBitmap;
    }

    private void RenderCircle()
    {
        if (skCanvas == null || skBitmap == null || uiBitmap == null || pixelBuffer == null) {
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
        
        // using var paint = new SKPaint { Color = SKColors.DodgerBlue, IsAntialias = true, Style = SKPaintStyle.Fill };
        // skCanvas.DrawCircle((float)(pixelWidth * 0.5), (float)(pixelHeight * 0.5), 40f, paint);

        // Copy SKBitmap pixels into the reusable buffer and blit to WriteableBitmap
        IntPtr srcPtr = skBitmap.GetPixels();
        Marshal.Copy(srcPtr, pixelBuffer, 0, pixelBuffer.Length);

        using Stream dstStream = uiBitmap.PixelBuffer.AsStream();
        dstStream.Seek(0, SeekOrigin.Begin);
        dstStream.Write(pixelBuffer, 0, pixelBuffer.Length);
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
        skCanvas?.Dispose();
        skBitmap?.Dispose();
        pixelBuffer = null;
        uiBitmap = null;
    }
}
