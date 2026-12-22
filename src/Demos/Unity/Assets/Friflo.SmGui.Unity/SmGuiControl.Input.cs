// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


public sealed partial class SmGuiControl
{
    public void OnPointerDown(PointerEventData eventData)
    {
        EventSystem.current?.SetSelectedGameObject(gameObject);
        isFocused = true;
        ForwardPointer(eventData, isDown: true, isUp: false);
    }

    public void OnPointerUp(PointerEventData eventData) => ForwardPointer(eventData, isDown: false, isUp: true);

    public void OnPointerMove(PointerEventData eventData) => ForwardPointer(eventData, isDown: false, isUp: false);

    public void OnScroll(PointerEventData eventData)
    {
        receivedMouseInput = true;
        // Forward wheel delta to backend input state here.
    }

    public void OnSelect(BaseEventData eventData) => isFocused = true;

    public void OnDeselect(BaseEventData eventData) => isFocused = false;

    private void ForwardPointer(PointerEventData eventData, bool isDown, bool isUp)
    {
        if (rectTransform == null || !TryGetGuiMousePos(eventData, out var mousePos)) {
            return;
        }
        receivedMouseInput = true;
        bool isMove = !isDown && !isUp;
        
        // Debug.Log($"pos: {mousePos} isMove: {isMove} isDown: {isDown} isUp: {isUp}");
        inputMouse?.UpdateInput(guiBackend, eventData, mousePos, isMove, isDown, isUp);
    }

    private bool TryGetGuiMousePos(PointerEventData eventData, out System.Numerics.Vector2 uv)
    {
        uv = default;
        var size = GetTargetSize();
        if (size.x <= 0f || size.y <= 0f || transform is not RectTransform rt) { return false; }

        // Resolve the raycast camera only when the Canvas is not in Overlay mode.
        var canvas = (eventData.pointerPressRaycast.module as GraphicRaycaster)?.GetComponent<Canvas>() ?? GetComponentInParent<Canvas>();
        var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? eventData.pressEventCamera ?? canvas.worldCamera : null;

        var rect = rt.rect;
        if (rect.width <= 0f || rect.height <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, eventData.position, cam, out var p)) { return false; }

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