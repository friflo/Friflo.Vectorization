// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Numerics;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

// ReSharper disable InconsistentNaming
// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Uno;


[Public]
public sealed class UnoInputMouse
{
    private readonly SmGuiBackend backend;
    private readonly UIElement element;
    private static MouseCursor _mouseCursor;

    internal UnoInputMouse(UIElement element, SmGuiBackend backend)
    {
        this.element = element;
        this.backend = backend;
        element.PointerMoved        += HandlePointerMoved;
        element.PointerPressed      += HandlePointerPressed;
        element.PointerReleased     += HandlePointerReleased;
        element.PointerWheelChanged += HandlePointerWheelChanged;
    }

    internal void Dispose()
    {
        element.PointerMoved        -= HandlePointerMoved;
        element.PointerPressed      -= HandlePointerPressed;
        element.PointerReleased     -= HandlePointerReleased;
        element.PointerWheelChanged -= HandlePointerWheelChanged;
    }

    private void HandlePointerMoved(object sender, PointerRoutedEventArgs e)
    {
        var pos = GetScaledPosition(e);
        backend.AddEvent(new SmEvent(SmEventType.MouseMotion, pos));
    }

    private void HandlePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(element);
        var pos = GetScaledPosition(point);
        var button = MapMouseButton(point.Properties.PointerUpdateKind);
        backend.AddEvent(new SmEvent(SmEventType.MouseButtonDown, button, pos));
    }

    private void HandlePointerReleased(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(element);
        var pos = GetScaledPosition(point);
        var button = MapMouseButton(point.Properties.PointerUpdateKind);
        backend.AddEvent(new SmEvent(SmEventType.MouseButtonUp, button, pos));
    }

    private void HandlePointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        var props = e.GetCurrentPoint(element).Properties;
        // Normalize wheel delta similar to SDL wheel ticks
        float wheelX = props.IsHorizontalMouseWheel ? props.MouseWheelDelta / 120f : 0f;
        float wheelY = !props.IsHorizontalMouseWheel ? props.MouseWheelDelta / 120f : 0f;
        backend.AddEvent(new SmEvent(SmEventType.MouseWheel) { wheel = new Vector2(wheelX, wheelY) });
    }

    private Vector2 GetScaledPosition(PointerRoutedEventArgs e)
    {
        return GetScaledPosition(e.GetCurrentPoint(element));
    }

    private static Vector2 GetScaledPosition(PointerPoint point)
    {
        var dpiScale = new Vector2(1,1); // TODO
        return new Vector2(dpiScale.X * (float)point.Position.X, dpiScale.Y * (float)point.Position.Y);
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
    public static void SetMouseCursor(SmGuiBackend backend, SkiaGuiControl control)
    {
        var cursor = backend.input.CurrentCursor;
        if (cursor == _mouseCursor) {
            return;
        }
        _mouseCursor = cursor;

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

