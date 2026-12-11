// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Avalonia.Input;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Avalonia;


[Public]
public class AvaloniaInputKeys : IDisposable
{
    private readonly SmGuiBackend   backend;
    private readonly SkiaGuiControl control;

    internal AvaloniaInputKeys(SkiaGuiControl control, SmGuiBackend backend)
    {
        this.backend = backend;
        this.control = control;
        control.KeyDown += HandleKeyDown;
        control.KeyUp   += HandleKeyUp;
    }

    public void Dispose()
    {
        control.KeyDown -= HandleKeyDown;
        control.KeyUp   -= HandleKeyUp;
    }

    private void HandleKeyDown(object? sender, KeyEventArgs e)
    {
        if (TryMapKey(e.Key, out var keyCode)) {
            var keyEvent = new KeyEvent { code = keyCode, isDown = true };
            backend.AddEvent(new SmEvent(SmEventType.KeyDown, keyEvent));
            control.InvalidateGui();
        }
    }

    private void HandleKeyUp(object? sender, KeyEventArgs e)
    {
        if (TryMapKey(e.Key, out var keyCode)) {
            var keyEvent = new KeyEvent { code = keyCode, isDown = false };
            backend.AddEvent(new SmEvent(SmEventType.KeyUp, keyEvent));
            control.InvalidateGui();
        }
    }

    private static bool TryMapKey(Key avaloniaKey, out KeyCode keyCode)
    {
        if (avaloniaKey == Key.None) {
            keyCode = default;
            return false;
        }
        keyCode = avaloniaKey switch {
            Key.Tab    => KeyCode.Tab,
            Key.Return => KeyCode.Return,
            Key.Space  => KeyCode.Space,
            Key.Left   => KeyCode.Left,
            Key.Right  => KeyCode.Right,
            Key.Up     => KeyCode.Up,
            Key.Down   => KeyCode.Down,

            _ => default,
        };
        return keyCode != default;
    }
}