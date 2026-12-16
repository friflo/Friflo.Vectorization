// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Godot;
using CursorShape = Godot.DisplayServer.CursorShape;
using Vector2 = System.Numerics.Vector2;

// ReSharper disable MergeIntoPattern
// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


public static class GodotInputMouse
{
    public static void UpdateInput(SmGuiBackend? backend, InputEvent ev)
    {
        if (backend == null) return;
        
        // --- mouse events
        if (ev is InputEventMouseMotion mouseMotion) {
            backend.AddMousePositionState(mouseMotion.Position.X, mouseMotion.Position.Y);
            return;
        }
        if (ev is InputEventMouseButton mouseButton) {
            var mousePos = new Vector2(mouseButton.Position.X, mouseButton.Position.Y);
            if (TryMapMouseButton(mouseButton.ButtonIndex, out var smButton)) {
                var action = mouseButton.Pressed ? SmEventType.MouseButtonDown : SmEventType.MouseButtonUp;
                backend.AddEvent(new SmEvent(action, smButton, mousePos));
                return;
            }
            if (!mouseButton.Pressed) {
                return;
            }
            var wheel = new Vector2();
            switch (mouseButton.ButtonIndex) {
                case MouseButton.WheelUp:       wheel.Y++; break;
                case MouseButton.WheelDown:     wheel.Y--; break;
                case MouseButton.WheelLeft:     wheel.X--; break;
                case MouseButton.WheelRight:    wheel.X++; break;
                default:
                    return;
            }
            backend.AddEvent(new SmEvent(SmEventType.MouseWheel) { wheel = wheel });
        }
    }

    private static bool TryMapMouseButton(MouseButton buttonIndex, out SmMouseButton smButton)
    {
        smButton = buttonIndex switch {
            MouseButton.Left        => SmMouseButton.Left,
            MouseButton.Right       => SmMouseButton.Right,
            MouseButton.Middle      => SmMouseButton.Middle,
            MouseButton.Xbutton1    => SmMouseButton.X1,
            MouseButton.Xbutton2    => SmMouseButton.X2,
            _                       => default,
        };
        return buttonIndex is MouseButton.Left or MouseButton.Right or MouseButton.Middle or MouseButton.Xbutton1 or MouseButton.Xbutton2;
    }
    
    public static void SetMouseCursor(SmGuiBackend? backend)
    {
        if (backend == null) return;
        var cursor = backend.input.CurrentCursor;
            
        var shape = cursor switch  {
            MouseCursor.Arrow       => CursorShape.Arrow,
            MouseCursor.ResizeN     => CursorShape.Vsize,
            MouseCursor.ResizeS     => CursorShape.Vsize,
            MouseCursor.ResizeE     => CursorShape.Hsize,
            MouseCursor.ResizeW     => CursorShape.Hsize,
            MouseCursor.ResizeNW    => CursorShape.Fdiagsize,
            MouseCursor.ResizeSE    => CursorShape.Fdiagsize,
            MouseCursor.ResizeNE    => CursorShape.Bdiagsize,
            MouseCursor.ResizeSW    => CursorShape.Bdiagsize,
            _                       => CursorShape.Arrow
        };
        // in Godot the CursorShape is not a permanent state. It must always be set
        DisplayServer.CursorSetShape(shape);
    }
}
