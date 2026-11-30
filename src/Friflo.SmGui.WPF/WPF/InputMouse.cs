// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Windows.Input;
using SkiaSharp.Views.WPF;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WPF;


[Public]
public class WpfInputMouse
{
    private readonly    SmGuiBackend    backend;
    private readonly    SKGLElement     element;
    private             MouseCursor     mouseCursor;

    
    internal WpfInputMouse (SKGLElement element, SmGuiBackend backend) {
        this.backend = backend;
        this.element = element;
    }
        
    [Public]
    public void UpdateInput()
    {
        // --- mouse events
        var mouse = Mouse.GetPosition(element);
        var canvasSize = element.CanvasSize;
        var x = mouse.X * canvasSize.Width  / element.ActualWidth; 
        var y = mouse.Y * canvasSize.Height / element.ActualHeight; 
        
        backend.AddMousePositionState((float)x, (float)y);
        backend.AddMouseButtonState(SmMouseButton.Left,     Mouse.LeftButton    == MouseButtonState.Pressed);
        backend.AddMouseButtonState(SmMouseButton.Right,    Mouse.RightButton   == MouseButtonState.Pressed);
        backend.AddMouseButtonState(SmMouseButton.Middle,   Mouse.MiddleButton  == MouseButtonState.Pressed);
        backend.AddMouseButtonState(SmMouseButton.X1,       Mouse.XButton1      == MouseButtonState.Pressed);
        backend.AddMouseButtonState(SmMouseButton.X2,       Mouse.XButton2      == MouseButtonState.Pressed);
    }
    
    
    [Public]
    public void SetMouseCursor()
    {
        var cursor = backend.input.CurrentCursor;
        if (cursor == mouseCursor) {
            return;
        }
        mouseCursor = cursor;
            
        var wpfCursor = cursor switch {
            MouseCursor.Arrow       => Cursors.Arrow,
            MouseCursor.ResizeN     => Cursors.SizeNS,
            MouseCursor.ResizeS     => Cursors.SizeNS,
            MouseCursor.ResizeE     => Cursors.SizeWE,
            MouseCursor.ResizeW     => Cursors.SizeWE,
            MouseCursor.ResizeNW    => Cursors.SizeNWSE,
            MouseCursor.ResizeSE    => Cursors.SizeNWSE,
            MouseCursor.ResizeNE    => Cursors.SizeNESW,
            MouseCursor.ResizeSW    => Cursors.SizeNESW,
            _                       => Cursors.Arrow
        };
        element.Cursor = wpfCursor;
    }
}


