// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using MouseCursorShape = OpenTK.Windowing.Common.Input.MouseCursor;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.OpenTK;


public class OpenTkInputMouse
{
    public void UpdateInput(SmGuiBackend? backend, NativeWindow window)
    {
        if (backend == null) return;
        // --- mouse events
        var mouse = window.MouseState;
        backend.AddMousePositionState(mouse.X, mouse.Y);
        backend.AddMouseButtonState(SmMouseButton.Left,     mouse.IsButtonDown(MouseButton.Left));
        backend.AddMouseButtonState(SmMouseButton.Right,    mouse.IsButtonDown(MouseButton.Right));
        backend.AddMouseButtonState(SmMouseButton.Middle,   mouse.IsButtonDown(MouseButton.Middle));
        backend.AddMouseButtonState(SmMouseButton.X1,       mouse.IsButtonDown(MouseButton.Button4));
        backend.AddMouseButtonState(SmMouseButton.X2,       mouse.IsButtonDown(MouseButton.Button5));
    }
    
    private MouseCursor mouseCursor;
    
    public void SetMouseCursor(SmGuiBackend? backend, NativeWindow window)
    {
        if (backend == null) return;
        var cursor = backend.input.CurrentCursor;
        if (cursor == mouseCursor) {
            return;
        }
        mouseCursor = cursor;
            
        MouseCursorShape shape = cursor switch  {
            MouseCursor.Arrow       => MouseCursorShape.Default,
            MouseCursor.ResizeN     => MouseCursorShape.ResizeNS,
            MouseCursor.ResizeS     => MouseCursorShape.ResizeNS,
            MouseCursor.ResizeE     => MouseCursorShape.ResizeEW,
            MouseCursor.ResizeW     => MouseCursorShape.ResizeEW,
            MouseCursor.ResizeNW    => MouseCursorShape.ResizeNWSE,
            MouseCursor.ResizeSE    => MouseCursorShape.ResizeNWSE,
            MouseCursor.ResizeNE    => MouseCursorShape.ResizeNESW,
            MouseCursor.ResizeSW    => MouseCursorShape.ResizeNESW,
            _                       => MouseCursorShape.Default
        };
        window.Cursor = shape;
    }
}