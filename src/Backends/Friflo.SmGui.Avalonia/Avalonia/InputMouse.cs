// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Numerics;
using Avalonia.Input;

// ReSharper disable InconsistentNaming
// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Avalonia;


[Public]
public sealed class AvaloniaInputMouse: IDisposable
{
    private readonly    SmGuiBackend    backend;
    private readonly    SkiaGuiControl  control;
    private             MouseCursor     mouseCursor;

    internal AvaloniaInputMouse(SkiaGuiControl control, SmGuiBackend backend)
    {
        this.control = control;
        this.backend = backend;
        control.PointerMoved        += HandlePointerMoved;
        control.PointerPressed      += HandlePointerPressed;
        control.PointerReleased     += HandlePointerReleased;
        control.PointerWheelChanged += HandlePointerWheelChanged;
    }

    public void Dispose()
    {
        control.PointerMoved        -= HandlePointerMoved;
        control.PointerPressed      -= HandlePointerPressed;
        control.PointerReleased     -= HandlePointerReleased;
        control.PointerWheelChanged -= HandlePointerWheelChanged;
    }

    private void HandlePointerMoved(object? sender, PointerEventArgs e)
    {
        var point   = e.GetCurrentPoint(control);
        var pos     = GetScaledPosition(point);
        backend.AddEvent(new SmEvent(SmEventType.MouseMotion, pos));
        control.InvalidateGui();
    }

    private void HandlePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var point   = e.GetCurrentPoint(control);
        var pos     = GetScaledPosition(point);
        var button  = MapMouseButton(point.Properties.PointerUpdateKind);
        backend.AddEvent(new SmEvent(SmEventType.MouseButtonDown, button, pos));
        control.InvalidateGui();
    }

    private void HandlePointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        var point   = e.GetCurrentPoint(control);
        var pos     = GetScaledPosition(point);
        var button  = MapMouseButton(point.Properties.PointerUpdateKind);
        backend.AddEvent(new SmEvent(SmEventType.MouseButtonUp, button, pos));
        control.InvalidateGui();
    }

    private void HandlePointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        // Avalonia provides already normalized wheel deltas
        float wheelX = (float)e.Delta.X;
        float wheelY = (float)e.Delta.Y;
        backend.AddEvent(new SmEvent(SmEventType.MouseWheel) { wheel = new Vector2(wheelX, wheelY) });
        control.InvalidateGui();
    }

    private Vector2 GetScaledPosition(in PointerPoint point)
    {
        var dpiScale = control.CanvasScale;
        return new Vector2((float)(dpiScale * point.Position.X), (float)(dpiScale * point.Position.Y));
    }

    private static SmMouseButton MapMouseButton(PointerUpdateKind kind)
    {
        return kind switch {
            PointerUpdateKind.LeftButtonPressed    or PointerUpdateKind.LeftButtonReleased    => SmMouseButton.Left,
            PointerUpdateKind.RightButtonPressed   or PointerUpdateKind.RightButtonReleased   => SmMouseButton.Right,
            PointerUpdateKind.MiddleButtonPressed  or PointerUpdateKind.MiddleButtonReleased  => SmMouseButton.Middle,
            PointerUpdateKind.XButton1Pressed      or PointerUpdateKind.XButton1Released      => SmMouseButton.X1,
            PointerUpdateKind.XButton2Pressed      or PointerUpdateKind.XButton2Released      => SmMouseButton.X2,
            _                                                                                 => default
        };
    }

    private static readonly Cursor CursorArrow       = new(StandardCursorType.Arrow);
    private static readonly Cursor CursorResizeNS    = new(StandardCursorType.SizeNorthSouth);
    private static readonly Cursor CursorResizeEW    = new(StandardCursorType.SizeWestEast);
    private static readonly Cursor CursorResizeNW    = new(StandardCursorType.TopLeftCorner);
    private static readonly Cursor CursorResizeSE    = new(StandardCursorType.BottomRightCorner);
    private static readonly Cursor CursorResizeNE    = new(StandardCursorType.TopRightCorner);
    private static readonly Cursor CursorResizeSW    = new(StandardCursorType.BottomLeftCorner);

    [Public]
    public void SetMouseCursor()
    {
        var cursor = backend.input.CurrentCursor;
        if (cursor == mouseCursor) {
            return;
        }
        mouseCursor = cursor;

        // Reuse static Cursor instances without per-change allocations
        var avaloniaCursor = cursor switch {
            MouseCursor.Arrow                           => CursorArrow,
            MouseCursor.ResizeN or MouseCursor.ResizeS  => CursorResizeNS,
            MouseCursor.ResizeE or MouseCursor.ResizeW  => CursorResizeEW,
            MouseCursor.ResizeNW                        => CursorResizeNW,
            MouseCursor.ResizeSE                        => CursorResizeSE,
            MouseCursor.ResizeNE                        => CursorResizeNE,
            MouseCursor.ResizeSW                        => CursorResizeSW,
            _                                           => CursorArrow
        };
        control.Cursor = avaloniaCursor;
    }
}
