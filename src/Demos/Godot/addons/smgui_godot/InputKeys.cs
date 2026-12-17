// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Godot;

// ReSharper disable MergeIntoPattern
// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


public static class GodotInputKeys
{
    public static void UpdateInput(SmGuiBackend? backend, InputEvent ev)
    {
        if (backend == null) {
            return;
        }
        // --- keyboard events
        if (ev is InputEventKey keyEvent) {
            if (TryMapKey(keyEvent.Keycode, out KeyCode keyCode)) {
                var isKeyDown = keyEvent.Pressed;
                var smKeyEvent = new KeyEvent { code = keyCode, isDown = isKeyDown };
                backend.AddEvent(new SmEvent(isKeyDown ? SmEventType.KeyDown : SmEventType.KeyUp, smKeyEvent));
            }
        }
    }
    
    private static bool TryMapKey(Key godotKey, out KeyCode keyCode)
    {
        if (godotKey == Key.None) {
            keyCode = default;
            return false;
        }
        keyCode = godotKey switch {
            Key.Tab     => KeyCode.Tab,
            Key.Enter   => KeyCode.Return,
            Key.KpEnter => KeyCode.Return,
            Key.Space   => KeyCode.Space,
            //
            Key.Left    => KeyCode.Left,
            Key.Right   => KeyCode.Right,
            Key.Up      => KeyCode.Up,
            Key.Down    => KeyCode.Down,

            _           => default,
        };
        return keyCode != default;
    }
}
