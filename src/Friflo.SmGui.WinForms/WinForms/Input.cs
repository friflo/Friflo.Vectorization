// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinForms;


using System.Windows.Forms;

public static class WinFormsInput
{
    private static readonly Keys[] AllKeys          = Enum.GetValues<Keys>();
    private static readonly bool[] KeyDownStates    = new bool[65536];
    
    public static void Attach(Control control)
    {
        // Track key states from WinForms control events
        control.KeyDown += (_, e) => KeyDownStates[(int)e.KeyCode] = true;
        control.KeyUp   += (_, e) => KeyDownStates[(int)e.KeyCode] = false;
    }

    public static void UpdateInput(SmGuiBackend backend, Control control)
    {
        // --- mouse events
        var mouse = control.PointToClient(Cursor.Position);
        var buttons = Control.MouseButtons;
        backend.AddMousePositionState(mouse.X, mouse.Y);
        backend.AddMouseButtonState(SmMouseButton.Left,     (buttons & MouseButtons.Left)     != 0);
        backend.AddMouseButtonState(SmMouseButton.Right,    (buttons & MouseButtons.Right)    != 0);
        backend.AddMouseButtonState(SmMouseButton.Middle,   (buttons & MouseButtons.Middle)   != 0);
        backend.AddMouseButtonState(SmMouseButton.X1,       (buttons & MouseButtons.XButton1) != 0);
        backend.AddMouseButtonState(SmMouseButton.X2,       (buttons & MouseButtons.XButton2) != 0);
        
        // --- keyboard events
        var keyStates = KeyDownStates;
        foreach (var key in AllKeys)
        {
            if (!TryMapKey(key, out KeyCode keyCode)) {
                continue;
            }
            var idx = (int)key;
            if ((uint)idx >= (uint)keyStates.Length) {
                continue;
            }
            var isKeyDown = keyStates[idx];
            if (keyStates[idx] == isKeyDown) {
                continue;
            }
            keyStates[idx] = isKeyDown;
            var keyEvent = new KeyEvent { code = keyCode, isDown = isKeyDown };
            backend.AddEvent(new SmEvent(isKeyDown ? SmEventType.KeyDown : SmEventType.KeyUp, keyEvent));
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
    
    private static MouseCursor _mouseCursor;
    
    public static void SetMouseCursor(SmGuiBackend backend, Control control)
    {
        var cursor = backend.input.CurrentCursor;
        if (cursor == _mouseCursor) {
            return;
        }
        _mouseCursor = cursor;
            
        var winCursor = cursor switch  {
            MouseCursor.Arrow       => Cursors.Default,
            MouseCursor.ResizeN     => Cursors.SizeNS,
            MouseCursor.ResizeS     => Cursors.SizeNS,
            MouseCursor.ResizeE     => Cursors.SizeWE,
            MouseCursor.ResizeW     => Cursors.SizeWE,
            MouseCursor.ResizeNW    => Cursors.SizeNWSE,
            MouseCursor.ResizeSE    => Cursors.SizeNWSE,
            MouseCursor.ResizeNE    => Cursors.SizeNESW,
            MouseCursor.ResizeSW    => Cursors.SizeNESW,
            _                       => Cursors.Default
        };
        control.Cursor = winCursor;
    }
}

