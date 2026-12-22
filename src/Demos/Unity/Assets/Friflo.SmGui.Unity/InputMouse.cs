// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using UnityEngine;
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
        
    public void UpdateInput(SmGuiBackend? backend, PointerEventData ev, Vector2 mousePos, bool isMove, bool isDown, bool isUp)
    {
        if (backend == null) return;
        
        if (isMove) {
            backend.AddMousePositionState(mousePos.X, mousePos.Y);
            return;
        }
        if (isUp || isDown) {
            if (TryMapMouseButton(ev.button, out var smButton)) {
                var action = isDown ? SmEventType.MouseButtonDown : SmEventType.MouseButtonUp;
                backend.AddEvent(new SmEvent(action, smButton, mousePos));
                return;
            }
            if (!isDown) {
                return;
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
        }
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
    
    private MouseCursor lastCursor;
    
    public void SetMouseCursor(SmGuiBackend? backend)
    {
        if (backend == null) {
            return;
        }
        var cursor = backend.input.CurrentCursor;

        if (cursor == lastCursor) {
            return;
        }
        lastCursor = cursor;
        
        var pipeline = SmGuiPipeline.Instance;

        Texture2D? texture = cursor switch {
            MouseCursor.ResizeN  or MouseCursor.ResizeS     => pipeline.resizeNS,
            MouseCursor.ResizeE  or MouseCursor.ResizeW     => pipeline.resizeWE,
            MouseCursor.ResizeNE or MouseCursor.ResizeSW    => pipeline.resizeNESW,
            MouseCursor.ResizeNW or MouseCursor.ResizeSE    => pipeline.resizeNWSE,
            _                                               => null
        };

        var hotspot = texture != null ? new UnityEngine.Vector2(texture.width * 0.5f, texture.height * 0.5f) : UnityEngine.Vector2.zero;
        Cursor.SetCursor(texture, hotspot, CursorMode.Auto);
        // Debug.Log(cursor);
    }
}
