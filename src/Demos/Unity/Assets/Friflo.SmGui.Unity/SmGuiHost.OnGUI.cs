// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable


using UnityEngine;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


public sealed partial class SmGuiHost
{
    /// <summary>
    /// NOTE!
    /// Already the existence of <see cref="OnGUI"/> allocates memory every frame if <see cref="MonoBehaviour.useGUILayout"/> == true. <br/>
    /// So assign false in Awake().
    /// </summary>
    private void OnGUI()
    {
        var current = Event.current;
        UnityInputKeys.UpdateInput(host?.GuiHost, current);
        
        if (inputMode != InputMode.OnGUI) {
            return;
        }
        // if (current.type != EventType.Layout && current.type != EventType.Repaint)  Debug.Log(current.type);
        
        SmEventType mouseEventType;
        switch (current.type)
        {
            case EventType.MouseDown:   mouseEventType = SmEventType.MouseButtonDown;   break;
            case EventType.MouseUp:     mouseEventType = SmEventType.MouseButtonUp;     break;
            //   EventType.MouseMove:   mouseEventType = SmEventType.MouseMotion;       break;   requires Polling in Update()
            default:
                return;
        }
        SmMouseButton button = current.button switch {
            0 => SmMouseButton.Left,
            1 => SmMouseButton.Right,
            2 => SmMouseButton.Middle,
            _ => default
        };
        var pos = current.mousePosition;
        // Convert IMGUI top-left position to bottom-left screen space for TryGetGuiMousePos.
        var screenPos = new Vector2(pos.x, Screen.height - pos.y);
        if (rectTransform == null || !TryGetGuiMousePos(screenPos, out var mousePos)) {
            return;
        }
        inputMouse?.UpdateInput(host?.GuiHost, button, mousePos, mouseEventType);
    }
    
    private Vector2 lastScreenPos;

    private void HandleMouseMove()
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = UnityEngine.InputSystem.Mouse.current; // requires "Unity.InputSystem" in *.asmdef
        if (mouse == null) {
            return;
        }
        var screenPos = mouse.position.ReadValue();
#else
        // Is used via:
        // Edit > Project Settings > Player > Other Settings > Configuration
        //      Active Input Handling:   Input Manager (Old)
        var pos = Input.mousePosition;
        var screenPos = new Vector2(pos.x, pos.y);
#endif
        // Ignore frames where the cursor did not move.
        if (screenPos == lastScreenPos) {
            return;
        }
        lastScreenPos = screenPos;

        if (rectTransform == null || !TryGetGuiMousePos(screenPos, out var mousePos)) {
            return;
        }
        inputMouse?.UpdateInput(host?.GuiHost, default, mousePos, SmEventType.MouseMotion);
    }
}