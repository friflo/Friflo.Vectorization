// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if TODO

using System.Windows.Forms;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WPF;


[Public]
public static class WpfInputMouse
{
    [Public]
    public static void UpdateInput(SmGuiBackend backend, Control control)
    {
        // --- mouse events
        var mouse = control.PointToClient(Cursor.Position);
        var buttons = Control.MouseButtons;
        backend.AddMousePositionState(mouse.X, mouse.Y);
        backend.AddMouseButtonState(SmMouseButton.Left,     (buttons & MouseButtons.Left)     != 0);
        backend.AddMouseButtonState(SmMouseButton.Right,    (buttons & MouseButtons.Right)    != 0);
        backend.AddMouseButtonState(SmMouseButton.Middle,   (buttons & MouseButtons.Middle)   != 0);
        backend.AddMouseButtonState(SmMouseButton.X1,       (buttons & MouseButtons.XButton1) != 0);
        backend.AddMouseButtonState(SmMouseButton.X2,       (buttons & MouseButtons.XButton2) != 0);
    }
    
    private static MouseCursor _mouseCursor;
    
    [Public]
    public static void SetMouseCursor(SmGuiBackend backend, Control control)
    {
        var cursor = backend.input.CurrentCursor;
        if (cursor == _mouseCursor) {
            return;
        }
        _mouseCursor = cursor;
            
        var winCursor = cursor switch  {
            MouseCursor.Arrow       => Cursors.Default,
            MouseCursor.ResizeN     => Cursors.SizeNS,
            MouseCursor.ResizeS     => Cursors.SizeNS,
            MouseCursor.ResizeE     => Cursors.SizeWE,
            MouseCursor.ResizeW     => Cursors.SizeWE,
            MouseCursor.ResizeNW    => Cursors.SizeNWSE,
            MouseCursor.ResizeSE    => Cursors.SizeNWSE,
            MouseCursor.ResizeNE    => Cursors.SizeNESW,
            MouseCursor.ResizeSW    => Cursors.SizeNESW,
            _                       => Cursors.Default
        };
        control.Cursor = winCursor;
    }
}

#endif
