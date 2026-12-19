// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Godot;
using CursorShape = Godot.DisplayServer.CursorShape;
using Vector2   = System.Numerics.Vector2;
using GdVector2 = Godot.Vector2;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable MergeIntoPattern
// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


public sealed class GodotInputMouse
{
    private readonly SmGuiControl control;
    
    public GodotInputMouse(SmGuiControl control) {
        this.control = control;
    }
        
    public bool UpdateInput(SmGuiBackend? backend, InputEvent ev)
    {
        if (backend == null) return false;
        
        if (ev is InputEventMouseMotion mouseMotion) {
            var mousePos = GetMousePos(mouseMotion.Position);
            backend.AddMousePositionState(mousePos.X, mousePos.Y);
            return true;
        }
        if (ev is InputEventMouseButton mouseButton) {

            if (TryMapMouseButton(mouseButton.ButtonIndex, out var smButton)) {
                var mousePos = GetMousePos(mouseButton.Position);
                var action = mouseButton.Pressed ? SmEventType.MouseButtonDown : SmEventType.MouseButtonUp;
                backend.AddEvent(new SmEvent(action, smButton, mousePos));
                return true;
            }
            if (!mouseButton.Pressed) {
                return true;
            }
            var wheel = new Vector2();
            switch (mouseButton.ButtonIndex) {
                case MouseButton.WheelUp:       wheel.Y++; break;
                case MouseButton.WheelDown:     wheel.Y--; break;
                case MouseButton.WheelLeft:     wheel.X--; break;
                case MouseButton.WheelRight:    wheel.X++; break;
                default:
                    return true;
            }
            backend.AddEvent(new SmEvent(SmEventType.MouseWheel) { wheel = wheel });
            return true;
        }
        return false;
    }
    
    private Vector2 GetMousePos(GdVector2 mousePos) {
        return new Vector2(mousePos.X, mousePos.Y);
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
    
    public void SetMouseCursor(SmGuiBackend? backend)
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
