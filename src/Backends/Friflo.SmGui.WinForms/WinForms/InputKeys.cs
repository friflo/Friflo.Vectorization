// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Windows.Forms;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinForms;


[Public]
public class WinFormsInputKeys
{
    private readonly    SmGuiBackend    backend;
    private readonly    SkiaGuiControl  control;
    
    internal WinFormsInputKeys(SkiaGuiControl control, SmGuiBackend backend) {
        this.backend = backend;
        this.control = control;
        control.KeyDown         += HandleKeyDown;
        control.KeyUp           += HandleKeyUp;
        control.PreviewKeyDown  += HandlePreviewKeyDown;
    }
    
    internal void Dispose() {
        control.KeyDown         -= HandleKeyDown;
        control.KeyUp           -= HandleKeyUp;
        control.PreviewKeyDown  -= HandlePreviewKeyDown;
    }
    
    private static void HandlePreviewKeyDown(object? sender, PreviewKeyDownEventArgs e)
    {
        if (e.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Tab) {
            e.IsInputKey = true;
        }
    }
    
    private void HandleKeyDown(object? sender, KeyEventArgs e)
    {
        if (TryMapKey(e.KeyCode, out var keyCode)) {
            var keyEvent = new KeyEvent { code = keyCode, isDown = true };
            backend.AddEvent(new SmEvent(SmEventType.KeyDown, keyEvent));
            control.InvalidateGui();
        }
    }
    
    private void HandleKeyUp(object? sender, KeyEventArgs e)
    {
        if (TryMapKey(e.KeyCode, out var keyCode)) {
            var keyEvent = new KeyEvent { code = keyCode, isDown = false };
            backend.AddEvent(new SmEvent(SmEventType.KeyUp, keyEvent));
            control.InvalidateGui();
        }
    }
    
    private static bool TryMapKey(Keys winKey, out KeyCode keyCode)
    {
        if (winKey == Keys.None) {
            keyCode = default;
            return false;
        }
        keyCode = winKey switch {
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

