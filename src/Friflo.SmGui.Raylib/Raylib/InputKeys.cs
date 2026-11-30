// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Raylib_cs;
using Rl = Raylib_cs.Raylib;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Raylib;


internal static class RaylibInputKeys
{
    private static readonly KeyboardKey[] AllKeys       = Enum.GetValues<KeyboardKey>();
    private static readonly bool[]        KeyDownStates = new bool[512];

    internal static void UpdateInput(SmGuiBackend backend)
    {
        // --- keyboard events
        var keyStates = KeyDownStates;
        foreach (var key in AllKeys)
        {
            int keyIndex = (int)key;
            if ((uint)keyIndex >= (uint)keyStates.Length) {
                continue;
            }
            if (!TryMapKey(key, out KeyCode keyCode)) {
                continue;
            }
            bool isKeyDown = Rl.IsKeyDown(key);
            if (keyStates[keyIndex] == isKeyDown) {
                continue;
            }
            keyStates[keyIndex] = isKeyDown;
            var keyEvent = new KeyEvent { code = keyCode, isDown = isKeyDown };
            backend.AddEvent(new SmEvent(isKeyDown ? SmEventType.KeyDown : SmEventType.KeyUp, keyEvent));
        }
    }

    private static bool TryMapKey(KeyboardKey rlKey, out KeyCode keyCode)
    {
        if (rlKey == KeyboardKey.Null) {
            keyCode = default;
            return false;
        }
        keyCode = rlKey switch {
            KeyboardKey.Tab    => KeyCode.Tab,
            KeyboardKey.Enter  => KeyCode.Return,
            KeyboardKey.Space  => KeyCode.Space,
            KeyboardKey.Left   => KeyCode.Left,
            KeyboardKey.Right  => KeyCode.Right,
            KeyboardKey.Up     => KeyCode.Up,
            KeyboardKey.Down   => KeyCode.Down,
            _                  => default,
        };
        return keyCode != default;
    }
}