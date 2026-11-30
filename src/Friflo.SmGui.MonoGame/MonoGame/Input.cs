// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Microsoft.Xna.Framework.Input;
using Xna = Microsoft.Xna.Framework.Input;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MonoGame;


public static class MonoGameInput
{
    public static void UpdateInput(SmGuiBackend backend)
    {
        // --- mouse events
        var mouse = Mouse.GetState();
        backend.AddMousePositionState(mouse.X, mouse.Y);
        backend.AddMouseButtonState(SmMouseButton.Left,     mouse.LeftButton    == ButtonState.Pressed);
        backend.AddMouseButtonState(SmMouseButton.Right,    mouse.RightButton   == ButtonState.Pressed);
        backend.AddMouseButtonState(SmMouseButton.Middle,   mouse.MiddleButton  == ButtonState.Pressed);
        backend.AddMouseButtonState(SmMouseButton.X1,       mouse.XButton1      == ButtonState.Pressed);
        backend.AddMouseButtonState(SmMouseButton.X2,       mouse.XButton2      == ButtonState.Pressed);
        
        MonoGameInputKeys.UpdateInput(backend);
    }
    
    private static MouseCursor _mouseCursor;
    
    public static void SetMouseCursor(SmGuiBackend backend)
    {
        var cursor = backend.input.CurrentCursor;
        if (cursor == _mouseCursor) {
            return;
        }
        _mouseCursor = cursor;
            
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