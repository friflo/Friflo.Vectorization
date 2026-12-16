// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Numerics;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using SkiaSharp.Views.Maui.Controls;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MAUI;


[Public]
public static class MauiInput
{
    private static Vector2 GetPosition(SKCanvasView targetView, PointerEventArgs pointerArgs)
    {
        Point? pos = pointerArgs.GetPosition(targetView);
        if (pos is { } p) {
            return new Vector2((float)(p.X * targetView.CanvasSize.Width  / targetView.Width),
                               (float)(p.Y * targetView.CanvasSize.Height / targetView.Height));
        }
        return default;
    }

    [Public]
    public static void AttachPointerGestures(SkiaGuiView targetView, SmGuiBackend backend)
    {
        // Attach pointer gestures to the MAUI view to feed SmGui mouse state.
        var pointerGesture = new PointerGestureRecognizer();

        pointerGesture.PointerMoved += (_, e) => {
            var pos = GetPosition(targetView.canvasView, e);
            backend.AddEvent(new SmEvent(SmEventType.MouseMotion, pos));
            targetView.InvalidateGui();
        };
        pointerGesture.PointerPressed += (_, e) => {
            var pos     = GetPosition(targetView.canvasView, e);
            var button  = MapPointerButton(e);
            backend.AddEvent(new SmEvent(SmEventType.MouseButtonDown, button, pos));
            targetView.InvalidateGui();
        };
        pointerGesture.PointerReleased += (_, e) => {
            var pos     = GetPosition(targetView.canvasView, e);
            var button  = MapPointerButton(e);
            backend.AddEvent(new SmEvent(SmEventType.MouseButtonUp, button, pos));
            targetView.InvalidateGui();
        };
        targetView.GestureRecognizers.Add(pointerGesture);
        
#if WINDOWS
        if (targetView.Handler?.PlatformView is Microsoft.UI.Xaml.UIElement winElement) {
            winElement.PointerWheelChanged += (sender, args) => {
                var point = args.GetCurrentPoint((Microsoft.UI.Xaml.UIElement)sender);
                int delta = point.Properties.MouseWheelDelta;
                var wheel = new Vector2(0, delta <  0 ? -1 : 1);
                backend.AddEvent(new SmEvent(SmEventType.MouseWheel)  { wheel = wheel });
                targetView.InvalidateGui();
            };
        }
#endif
    }
    
    private static SmMouseButton MapPointerButton(PointerEventArgs e)
    {
        // Map MAUI pointer button flags to SmGui mouse buttons.
        if ((e.Button & ButtonsMask.Primary) != 0) {
            return SmMouseButton.Left;
        }
        if ((e.Button & ButtonsMask.Secondary) != 0) {
            return SmMouseButton.Right;
        }
        return default;
    }
}
