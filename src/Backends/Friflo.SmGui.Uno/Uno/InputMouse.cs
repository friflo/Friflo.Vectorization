// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Numerics;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;

// ReSharper disable InconsistentNaming
// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Uno;


[Public]
public sealed class UnoInputMouse
{
    private readonly    SmGuiBackend    backend;
    private readonly    SkiaGuiControl  control;
    private             MouseCursor     mouseCursor;

    internal UnoInputMouse(SkiaGuiControl control, SmGuiBackend backend)
    {
        this.control = control;
        this.backend = backend;
        control.PointerMoved        += HandlePointerMoved;
        control.PointerPressed      += HandlePointerPressed;
        control.PointerReleased     += HandlePointerReleased;
        control.PointerWheelChanged += HandlePointerWheelChanged;
    }

    internal void Dispose()
    {
        control.PointerMoved        -= HandlePointerMoved;
        control.PointerPressed      -= HandlePointerPressed;
        control.PointerReleased     -= HandlePointerReleased;
        control.PointerWheelChanged -= HandlePointerWheelChanged;
    }

    private void HandlePointerMoved(object sender, PointerRoutedEventArgs e)
    {
        var point   = e.GetCurrentPoint(control);
        var pos     = GetPosition(point);
        backend.AddEvent(new SmEvent(SmEventType.MouseMotion, pos));
        control.InvalidateGui();
    }

    private void HandlePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var point   = e.GetCurrentPoint(control);
        var pos     = GetPosition(point);
        var button  = MapMouseButton(point.Properties.PointerUpdateKind);
        backend.AddEvent(new SmEvent(SmEventType.MouseButtonDown, button, pos));
        control.InvalidateGui();
    }

    private void HandlePointerReleased(object sender, PointerRoutedEventArgs e)
    {
        var point   = e.GetCurrentPoint(control);
        var pos     = GetPosition(point);
        var button  = MapMouseButton(point.Properties.PointerUpdateKind);
        backend.AddEvent(new SmEvent(SmEventType.MouseButtonUp, button, pos));
        control.InvalidateGui();
    }

    private void HandlePointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        var props   = e.GetCurrentPoint(control).Properties;
        // Normalize wheel delta similar to SDL wheel ticks
        float wheelX = props.IsHorizontalMouseWheel  ? props.MouseWheelDelta / 120f : 0f;
        float wheelY = !props.IsHorizontalMouseWheel ? props.MouseWheelDelta / 120f : 0f;
        backend.AddEvent(new SmEvent(SmEventType.MouseWheel) { wheel = new Vector2(wheelX, wheelY) });
        control.InvalidateGui();
    }

    private Vector2 GetPosition(PointerPoint point)
    {
        var scale = control.XamlRoot?.RasterizationScale ?? 1.0;
        return new Vector2((float)(scale * point.Position.X), (float)(scale * point.Position.Y));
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

    private static readonly InputCursor CursorArrow         = InputSystemCursor.Create(InputSystemCursorShape.Arrow);
    private static readonly InputCursor CursorResizeNS      = InputSystemCursor.Create(InputSystemCursorShape.SizeNorthSouth);
    private static readonly InputCursor CursorResizeEW      = InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast);
    private static readonly InputCursor CursorResizeNWSE    = InputSystemCursor.Create(InputSystemCursorShape.SizeNorthwestSoutheast);
    private static readonly InputCursor CursorResizeNESW    = InputSystemCursor.Create(InputSystemCursorShape.SizeNortheastSouthwest);

    [Public]
    public void SetMouseCursor()
    {
        var cursor = backend.input.CurrentCursor;
        if (cursor == mouseCursor) {
            return;
        }
        mouseCursor = cursor;

        // Reuse static cursor fields without dictionary overhead
        var unoCursor = cursor switch {
            MouseCursor.Arrow                               => CursorArrow,
            MouseCursor.ResizeN  or MouseCursor.ResizeS     => CursorResizeNS,
            MouseCursor.ResizeE  or MouseCursor.ResizeW     => CursorResizeEW,
            MouseCursor.ResizeNW or MouseCursor.ResizeSE    => CursorResizeNWSE,
            MouseCursor.ResizeNE or MouseCursor.ResizeSW    => CursorResizeNESW,
            _                                               => CursorArrow
        };
        control.Cursor = unoCursor;
    }
}

