// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Microsoft.Xna.Framework.Input;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MonoGame;


public partial class MonoGameInput
{
    private readonly Keys[] allKeys          = Enum.GetValues<Keys>();
    private readonly bool[] keyDownStates    = new bool[256];
    
    public void UpdateInput(LocalHost? host) {
        UpdateKeys(host);
        UpdateMouse(host);
    }
    
    private void UpdateKeys(LocalHost? host)
    {
        if (host == null) return;
        // --- keyboard events
        var keyboard = Keyboard.GetState();
        var keyStates = keyDownStates;
        foreach (var key in allKeys)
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
            host.AddEvent(new SmEvent(isKeyDown ? SmEventType.KeyDown : SmEventType.KeyUp, keyEvent));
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