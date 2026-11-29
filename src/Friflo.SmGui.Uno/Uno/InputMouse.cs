// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if TODO

using System.Windows;
using System.Windows.Input;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.UNO;


[Public]
public static class UnoInputMouse
{
    [Public]
    public static void UpdateInput(SmGuiBackend backend, IInputElement element)
    {
        // --- mouse events
        var mouse = Mouse.GetPosition(element);
        backend.AddMousePositionState((float)mouse.X, (float)mouse.Y);
        backend.AddMouseButtonState(SmMouseButton.Left,     Mouse.LeftButton    == MouseButtonState.Pressed);
        backend.AddMouseButtonState(SmMouseButton.Right,    Mouse.RightButton   == MouseButtonState.Pressed);
        backend.AddMouseButtonState(SmMouseButton.Middle,   Mouse.MiddleButton  == MouseButtonState.Pressed);
        backend.AddMouseButtonState(SmMouseButton.X1,       Mouse.XButton1      == MouseButtonState.Pressed);
        backend.AddMouseButtonState(SmMouseButton.X2,       Mouse.XButton2      == MouseButtonState.Pressed);
    }
    
    private static MouseCursor _mouseCursor;
    
    [Public]
    public static void SetMouseCursor(SmGuiBackend backend, FrameworkElement element)
    {
        var cursor = backend.input.CurrentCursor;
        if (cursor == _mouseCursor) {
            return;
        }
        _mouseCursor = cursor;
            
        var wpfCursor = cursor switch {
            MouseCursor.Arrow       => Cursors.Arrow,
            MouseCursor.ResizeN     => Cursors.SizeNS,
            MouseCursor.ResizeS     => Cursors.SizeNS,
            MouseCursor.ResizeE     => Cursors.SizeWE,
            MouseCursor.ResizeW     => Cursors.SizeWE,
            MouseCursor.ResizeNW    => Cursors.SizeNWSE,
            MouseCursor.ResizeSE    => Cursors.SizeNWSE,
            MouseCursor.ResizeNE    => Cursors.SizeNESW,
            MouseCursor.ResizeSW    => Cursors.SizeNESW,
            _                       => Cursors.Arrow
        };
        element.Cursor = wpfCursor;
    }
}

#endif