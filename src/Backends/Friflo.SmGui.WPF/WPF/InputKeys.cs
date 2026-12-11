// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Windows;
using System.Windows.Input;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WPF;


[Public]
public class WpfInputKeys : IDisposable
{
    private readonly SmGuiBackend   backend;
    private readonly SkiaGuiElement element;

    internal WpfInputKeys(SkiaGuiElement element, SmGuiBackend backend)
    {
        this.backend = backend;
        this.element = element;
        element.KeyDown += HandleKeyDown;
        element.KeyUp   += HandleKeyUp;
    }

    public void Dispose()
    {
        element.KeyDown -= HandleKeyDown;
        element.KeyUp   -= HandleKeyUp;
    }

    private void HandleKeyDown(object? sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (TryMapKey(key, out var keyCode)) {
            var keyEvent = new KeyEvent { code = keyCode, isDown = true };
            backend.AddEvent(new SmEvent(SmEventType.KeyDown, keyEvent));
            element.InvalidateVisual();
        }
    }

    private void HandleKeyUp(object? sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (TryMapKey(key, out var keyCode)) {
            var keyEvent = new KeyEvent { code = keyCode, isDown = false };
            backend.AddEvent(new SmEvent(SmEventType.KeyUp, keyEvent));
            element.InvalidateVisual();
        }
    }

    private static bool TryMapKey(Key wpfKey, out KeyCode keyCode)
    {
        if (wpfKey == Key.None) {
            keyCode = default;
            return false;
        }
        keyCode = wpfKey switch {
            Key.Tab => KeyCode.Tab,
            Key.Enter => KeyCode.Return,
            Key.Space => KeyCode.Space,
            //
            Key.Left => KeyCode.Left,
            Key.Right => KeyCode.Right,
            Key.Up => KeyCode.Up,
            Key.Down => KeyCode.Down,

            _ => default,
        };
        return keyCode != default;
    }
}

