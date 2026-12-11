// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Microsoft.UI.Xaml.Input;
using Windows.System;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinUI;


// [Public]
public class WinUiInputKeys
{
    private readonly SmGuiBackend   backend;
    private readonly SkiaGuiControl control;

    internal WinUiInputKeys(SkiaGuiControl control, SmGuiBackend backend)
    {
        this.backend = backend;
        this.control = control;
        control.KeyDown += HandleKeyDown;
        control.KeyUp   += HandleKeyUp;
    }

    internal void Dispose()
    {
        control.KeyDown -= HandleKeyDown;
        control.KeyUp   -= HandleKeyUp;
    }

    private void HandleKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (TryMapKey(e.Key, out var keyCode)) {
            var keyEvent = new KeyEvent { code = keyCode, isDown = true };
            backend.AddEvent(new SmEvent(SmEventType.KeyDown, keyEvent));
            control.InvalidateGui();
        }
    }

    private void HandleKeyUp(object sender, KeyRoutedEventArgs e)
    {
        if (TryMapKey(e.Key, out var keyCode)) {
            var keyEvent = new KeyEvent { code = keyCode, isDown = false };
            backend.AddEvent(new SmEvent(SmEventType.KeyUp, keyEvent));
            control.InvalidateGui();
        }
    }

    private static bool TryMapKey(VirtualKey unoKey, out KeyCode keyCode)
    {
        if (unoKey == VirtualKey.None) {
            keyCode = default;
            return false;
        }
        keyCode = unoKey switch {
            VirtualKey.Tab    => KeyCode.Tab,
            VirtualKey.Enter  => KeyCode.Return,
            VirtualKey.Space  => KeyCode.Space,
            VirtualKey.Left   => KeyCode.Left,
            VirtualKey.Right  => KeyCode.Right,
            VirtualKey.Up     => KeyCode.Up,
            VirtualKey.Down   => KeyCode.Down,

            _ => default,
        };
        return keyCode != default;
    }
}
