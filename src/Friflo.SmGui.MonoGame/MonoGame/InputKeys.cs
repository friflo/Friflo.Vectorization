// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Microsoft.Xna.Framework.Input;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MonoGame;


internal static class MonoGameInputKeys
{
    private static readonly Keys[] AllKeys          = Enum.GetValues<Keys>();
    private static readonly bool[] KeyDownStates    = new bool[256];
    
    internal static void UpdateInput(SmGuiBackend backend)
    {
        // --- keyboard events
        var keyboard = Keyboard.GetState();
        var keyStates = KeyDownStates;
        foreach (var key in AllKeys)
        {
            if (!TryMapKey(key, out KeyCode keyCode)) {
                continue;
            }
            var isKeyDown = keyboard.IsKeyDown(key);
            if (keyStates[(int)key] == isKeyDown) {
                continue;
            }
            keyStates[(int)key] = isKeyDown;
            var keyEvent = new KeyEvent { code = keyCode, isDown = isKeyDown };
            backend.AddEvent(new SmEvent(isKeyDown ? SmEventType.KeyDown : SmEventType.KeyUp, keyEvent));
        }
    }
    
    private static bool TryMapKey(Keys monoKey, out KeyCode keyCode)
    {
        if (monoKey == Keys.None) {
            keyCode = default;
            return false;
        }
        keyCode = monoKey switch {
            Keys.Tab    => KeyCode.Tab,
            Keys.Enter  => KeyCode.Return,
            Keys.Space  => KeyCode.Space,
            //
            Keys.Left   => KeyCode.Left,
            Keys.Right  => KeyCode.Right,
            Keys.Up     => KeyCode.Up,
            Keys.Down   => KeyCode.Down,

            _           => default,
        };
        return keyCode != default;
    }
}