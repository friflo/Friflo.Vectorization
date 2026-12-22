// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using UnityEngine;
using UnityEngine.EventSystems;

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
        if (rectTransform == null || !TryGetLocalUv(eventData, out var uv)) {
            return;
        }
        receivedMouseInput = true;
        bool isMove = !isDown && !isUp && eventData.delta.sqrMagnitude > 0f;
        isMove = true;
        var size = GetTargetSize();
        
        var pos = new System.Numerics.Vector2(uv.x, uv.y);
        Debug.Log($"pos: {pos} isMove: {isMove} isDown: {isDown} isUp: {isUp}");
        inputMouse?.UpdateInput(guiBackend, eventData, pos, isMove, isDown, isUp);
        
        // Debug.Log($"uv: {uv} isDown: {isDown} isUp: {isUp}");
    }

    private bool TryGetLocalUv(PointerEventData eventData, out Vector2 uv)
    {
        uv = default;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform!, eventData.position, eventData.pressEventCamera, out var local)) {
            return false;
        }
        var rect = rectTransform!.rect;
        if (rect.width <= 0f || rect.height <= 0f) {
            return false;
        }
        uv = new Vector2(
            (local.x - rect.xMin) / rect.width,
            (local.y - rect.yMin) / rect.height);
        return true;
    }

    private void ForwardKeyboardInput(UnityGuiBackend backend)
    {
        // Feed Input.inputString / KeyCode transitions into backend here.
        _ = backend;
    }
}