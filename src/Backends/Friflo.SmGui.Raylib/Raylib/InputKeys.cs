// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Raylib_cs;
using Rl = Raylib_cs.Raylib;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Raylib;


public partial class RaylibInput
{
    private readonly    KeyboardKey[] allKeys       = Enum.GetValues<KeyboardKey>();
    private readonly    bool[]        keyDownStates = new bool[512];
    
    public void UpdateInput(LocalHost? host) {
        UpdateKeys(host);
        UpdateMouse(host);
    }

    private void UpdateKeys(LocalHost? host)
    {
        if (host == null) return;
        // --- keyboard events
        var keyStates = keyDownStates;
        foreach (var key in allKeys)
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
            host.AddEvent(new SmEvent(isKeyDown ? SmEventType.KeyDown : SmEventType.KeyUp, keyEvent));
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