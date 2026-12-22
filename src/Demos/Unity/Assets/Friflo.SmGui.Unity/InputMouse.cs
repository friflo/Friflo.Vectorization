// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using UnityEngine.EventSystems;
using Vector2   = System.Numerics.Vector2;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable MergeIntoPattern
// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


public sealed class UnityInputMouse
{
    private readonly SmGuiControl control;
    
    public UnityInputMouse(SmGuiControl control) {
        this.control = control;
    }
        
    public bool UpdateInput(SmGuiBackend? backend, PointerEventData ev, Vector2 mousePos, bool isMove, bool isUp, bool isDown)
    {
        if (backend == null) return false;
        
        if (isMove) {
            backend.AddMousePositionState(mousePos.X, mousePos.Y);
            return true;
        }
        if (isUp || isDown) {

            if (TryMapMouseButton(ev.button, out var smButton)) {
                var action = isDown ? SmEventType.MouseButtonDown : SmEventType.MouseButtonUp;
                backend.AddEvent(new SmEvent(action, smButton, mousePos));
                return true;
            }
            if (!isDown) {
                return true;
            }
            /* var wheel = new Vector2();
            switch (mouseButton.ButtonIndex) {
                case MouseButton.WheelUp:       wheel.Y++; break;
                case MouseButton.WheelDown:     wheel.Y--; break;
                case MouseButton.WheelLeft:     wheel.X--; break;
                case MouseButton.WheelRight:    wheel.X++; break;
                default:
                    return true;
            }
            backend.AddEvent(new SmEvent(SmEventType.MouseWheel) { wheel = wheel }); */
            return true;
        }
        return false;
    }


    private static bool TryMapMouseButton(PointerEventData.InputButton inputButton, out SmMouseButton smButton)
    {
        smButton = inputButton switch {
            PointerEventData.InputButton.Left   => SmMouseButton.Left,
            PointerEventData.InputButton.Right  => SmMouseButton.Right,
            PointerEventData.InputButton.Middle => SmMouseButton.Middle,
            _                                   => default,
        };
        return smButton != default;
    }
    
    /*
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
    } */
}
