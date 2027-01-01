// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Microsoft.Xna.Framework.Input;
using Xna = Microsoft.Xna.Framework.Input;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MonoGame;


public partial class MonoGameInput
{
    private void UpdateMouse(LocalHost? host)
    {
        if (host == null) return;
        // --- mouse events
        var mouse = Mouse.GetState();
        host.AddMousePositionState(mouse.X, mouse.Y);
        host.AddMouseButtonState(SmMouseButton.Left,     mouse.LeftButton    == ButtonState.Pressed);
        host.AddMouseButtonState(SmMouseButton.Right,    mouse.RightButton   == ButtonState.Pressed);
        host.AddMouseButtonState(SmMouseButton.Middle,   mouse.MiddleButton  == ButtonState.Pressed);
        host.AddMouseButtonState(SmMouseButton.X1,       mouse.XButton1      == ButtonState.Pressed);
        host.AddMouseButtonState(SmMouseButton.X2,       mouse.XButton2      == ButtonState.Pressed);
    }
    
    private MouseCursor mouseCursor;
    
    public void SetMouseCursor(GuiHost? host)
    {
        if (host == null) return;
        var cursor = host.input.CurrentCursor;
        if (cursor == mouseCursor) {
            return;
        }
        mouseCursor = cursor;
            
        var monoCursor = cursor switch  {
            MouseCursor.Arrow       => Xna.MouseCursor.Arrow,
            MouseCursor.ResizeN     => Xna.MouseCursor.SizeNS,
            MouseCursor.ResizeS     => Xna.MouseCursor.SizeNS,
            MouseCursor.ResizeE     => Xna.MouseCursor.SizeWE,
            MouseCursor.ResizeW     => Xna.MouseCursor.SizeWE,
            MouseCursor.ResizeNW    => Xna.MouseCursor.SizeNWSE,
            MouseCursor.ResizeSE    => Xna.MouseCursor.SizeNWSE,
            MouseCursor.ResizeNE    => Xna.MouseCursor.SizeNESW,
            MouseCursor.ResizeSW    => Xna.MouseCursor.SizeNESW,
            _                       => Xna.MouseCursor.Arrow
        };
        Mouse.SetCursor(monoCursor);
    }
}