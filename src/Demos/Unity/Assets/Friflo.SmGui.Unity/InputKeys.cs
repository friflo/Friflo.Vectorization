// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using UnityEngine;

// ReSharper disable MergeIntoPattern
// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;

public static class UnityInputKeys
{
    public static void UpdateInput(SmGuiBackend? backend, Event ev)
    {
        if (backend == null) {
            return;
        }
        
        // --- keyboard events
        if (ev.type is EventType.KeyDown or EventType.KeyUp) {
            if (!TryMapKey(ev.keyCode, out var keyCode)) {
                return;
            }
            var isKeyDown = ev.type == EventType.KeyDown;
            var smKeyEvent = new KeyEvent { code = keyCode, isDown = isKeyDown };
            backend.AddEvent(new SmEvent(isKeyDown ? SmEventType.KeyDown : SmEventType.KeyUp, smKeyEvent));
        }
    }
    
    private static bool TryMapKey(UnityEngine.KeyCode godotKey, out KeyCode keyCode)
    {
        if (godotKey == UnityEngine.KeyCode.None) {
            keyCode = default;
            return false;
        }
        keyCode = godotKey switch {
            UnityEngine.KeyCode.Tab         => KeyCode.Tab,
            UnityEngine.KeyCode.Return      => KeyCode.Return,
            UnityEngine.KeyCode.Space       => KeyCode.Space,
            //
            UnityEngine.KeyCode.LeftArrow    => KeyCode.Left,
            UnityEngine.KeyCode.RightArrow   => KeyCode.Right,
            UnityEngine.KeyCode.UpArrow      => KeyCode.Up,
            UnityEngine.KeyCode.DownArrow    => KeyCode.Down,
            _           => default,
        };
        return keyCode != default;
    }
}