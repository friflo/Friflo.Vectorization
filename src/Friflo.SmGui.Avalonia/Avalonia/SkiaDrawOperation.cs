// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;


// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Avalonia;


internal sealed class SkiaDrawOperation : ICustomDrawOperation
{
    private readonly SkiaGuiControl control;
        
    internal SkiaDrawOperation(SkiaGuiControl control)
    {
        this.control = control;
    }

    // --- ICustomDrawOperation
    public Rect Bounds => control.CanvasBounds;

    public bool Equals(ICustomDrawOperation? other) {
        return other is SkiaDrawOperation op && op.Bounds.Equals(Bounds);
    }

    public void Dispose() { }

    public bool HitTest(Point p) => Bounds.Contains(p);

    public void Render(ImmediateDrawingContext context)
    {
        var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
        if (leaseFeature == null) {
            return;
        }
        using var lease = leaseFeature.Lease();
        var canvas = lease.SkCanvas;
        
        canvas.Save();
        control.RenderCanvas(canvas);
        canvas.Restore();
        
        // using var paint = new SKPaint { Color = SKColors.Coral, IsAntialias = true };
        // canvas.DrawCircle((float)(Bounds.Width / 2.0), (float)(Bounds.Height / 2.0), 40f, paint);
    }
}
