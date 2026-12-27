// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using UnityEngine;
using UnityEngine.EventSystems;


// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


public sealed partial class SmGuiHost
{
    /// <summary>
    /// This file contains interface implementations when using <see cref="EventSystem"/> to handle key and mouse input.<br/>
    /// This requires an active <see cref="EventSystem"/> with an <c>InputSystemUIInputModule</c> in the scene.
    /// </summary>
    [SerializeField] public InputMode inputMode;
    
    public void OnPointerDown(PointerEventData eventData)
    {
        EventSystem.current?.SetSelectedGameObject(gameObject);
        isFocused = true;
        ForwardPointer(eventData, SmEventType.MouseButtonDown);
    }

    public void OnPointerUp  (PointerEventData eventData) => ForwardPointer(eventData, SmEventType.MouseButtonUp);
    public void OnPointerMove(PointerEventData eventData) => ForwardPointer(eventData, SmEventType.MouseMotion);

    public void OnScroll(PointerEventData eventData)
    {
        receivedMouseInput = true;
        // Forward wheel delta to backend input state here.
    }

    public void OnSelect(BaseEventData eventData) => isFocused = true;

    public void OnDeselect(BaseEventData eventData) => isFocused = false;

    private void ForwardPointer(PointerEventData eventData, SmEventType mouseEventType)
    {
        if (inputMode != InputMode.EventSystem) {
            return;
        }
        if (rectTransform == null || !TryGetGuiMousePos(eventData.position, out var mousePos)) {
            return;
        }
        receivedMouseInput = true;
        
        // Debug.Log($"pos: {mousePos} {mouseEventType} {eventData.button}");
        var button = MapMouseButton(eventData.button);
        inputMouse?.UpdateInput(host?.GuiHost, button, mousePos, mouseEventType);
    }
    
    private static SmMouseButton MapMouseButton(PointerEventData.InputButton inputButton)
    {
        return inputButton switch {
            PointerEventData.InputButton.Left   => SmMouseButton.Left,
            PointerEventData.InputButton.Right  => SmMouseButton.Right,
            PointerEventData.InputButton.Middle => SmMouseButton.Middle,
            _                                   => default,
        };
    }

    private bool TryGetGuiMousePos(Vector2 screenPos, out System.Numerics.Vector2 uv)
    {
        uv = default;
        var size = GetTargetSize();
        if (size.x <= 0f || size.y <= 0f || transform is not RectTransform rt) { return false; }

        // Resolve the raycast camera only when the Canvas is not in 'Screen Space - Overlay' mode.
        var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

        var rect = rt.rect;
        if (rect.width <= 0f || rect.height <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPos, cam, out var p)) {
            return false;
        }
        float u = (p.x - rect.xMin) / rect.width;
        float v = 1f - (p.y - rect.yMin) / rect.height;
        if (u < 0f || u > 1f || v < 0f || v > 1f) { return false; }

        uv = new System.Numerics.Vector2(u * size.x, v * size.y);
        return true;
    }

    private void ForwardKeyboardInput(UnityGuiBackend backend)
    {
        // Feed Input.inputString / KeyCode transitions into backend here.
        _ = backend;
    }
}