// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Raylib_cs;
using Rl = Raylib_cs.Raylib;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Raylib;


public class RaylibInputMouse
{
    private MouseCursor mouseCursor;

    public void UpdateInput(SmGuiBackend? backend)
    {
        if (backend == null) return;
        // --- mouse events
        float mouseX = Rl.GetMouseX();
        float mouseY = Rl.GetMouseY();
        backend.AddMousePositionState(mouseX, mouseY);
        backend.AddMouseButtonState(SmMouseButton.Left,   Rl.IsMouseButtonDown(MouseButton.Left));
        backend.AddMouseButtonState(SmMouseButton.Right,  Rl.IsMouseButtonDown(MouseButton.Right));
        backend.AddMouseButtonState(SmMouseButton.Middle, Rl.IsMouseButtonDown(MouseButton.Middle));
        backend.AddMouseButtonState(SmMouseButton.X1,     Rl.IsMouseButtonDown(MouseButton.Side));
        backend.AddMouseButtonState(SmMouseButton.X2,     Rl.IsMouseButtonDown(MouseButton.Extra));
    }

    public void SetMouseCursor(SmGuiBackend? backend)
    {
        if (backend == null) return;
        var cursor = backend.input.CurrentCursor;
        if (cursor == mouseCursor) {
            return;
        }
        mouseCursor = cursor;

        var rlCursor = cursor switch {
            MouseCursor.Arrow    => Raylib_cs.MouseCursor.Arrow,
            MouseCursor.ResizeN  => Raylib_cs.MouseCursor.ResizeNs,
            MouseCursor.ResizeS  => Raylib_cs.MouseCursor.ResizeNs,
            MouseCursor.ResizeE  => Raylib_cs.MouseCursor.ResizeEw,
            MouseCursor.ResizeW  => Raylib_cs.MouseCursor.ResizeEw,
            MouseCursor.ResizeNW => Raylib_cs.MouseCursor.ResizeNwse,
            MouseCursor.ResizeSE => Raylib_cs.MouseCursor.ResizeNwse,
            MouseCursor.ResizeNE => Raylib_cs.MouseCursor.ResizeNesw,
            MouseCursor.ResizeSW => Raylib_cs.MouseCursor.ResizeNesw,
            _                    => Raylib_cs.MouseCursor.Arrow,
        };
        Rl.SetMouseCursor(rlCursor);
    }
}