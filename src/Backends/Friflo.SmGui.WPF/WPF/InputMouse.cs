// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Numerics;
using System.Windows;
using System.Windows.Input;
using SkiaSharp.Views.WPF;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WPF;


[Public]
public class WpfInputMouse : IDisposable
{
    private readonly    SmGuiBackend    backend;
    private readonly    SkiaGuiElement  element;
    private             MouseCursor     mouseCursor;

    internal WpfInputMouse (SkiaGuiElement element, SmGuiBackend backend) {
        this.backend = backend;
        this.element = element;
        element.MouseDown   += MouseDown;
        element.MouseUp     += MouseUp;
        element.MouseMove   += MouseMove;
        element.MouseWheel  += MouseWheel;
    }
    
    public void Dispose()
    {
        element.MouseDown   -= MouseDown;
        element.MouseUp     -= MouseUp;
        element.MouseMove   -= MouseMove;
        element.MouseWheel  -= MouseWheel;
    }
    
    private void MouseDown(object sender, MouseButtonEventArgs e) {
        var loc     = e.GetPosition(element);
        var pos     = GetPosition(loc);
        var button  = GetButton(e.ChangedButton);
        backend.AddEvent(new SmEvent(SmEventType.MouseButtonDown, button, pos));
        element.InvalidateGui();
    }
    
    private void MouseUp(object sender, MouseButtonEventArgs e) {
        var loc     = e.GetPosition(element);
        var pos     = GetPosition(loc);
        var button  = GetButton(e.ChangedButton);
        backend.AddEvent(new SmEvent(SmEventType.MouseButtonUp, button, pos));
        element.InvalidateGui();
    }
    
    private void MouseMove(object sender, MouseEventArgs e) {
        var loc     = e.GetPosition(element);
        var pos     = GetPosition(loc);
        backend.AddEvent(new SmEvent(SmEventType.MouseMotion, pos));
        element.InvalidateGui();
    }
    
    private void MouseWheel(object sender, MouseWheelEventArgs e) {
        var wheel = new Vector2(0, e.Delta <  0 ? -1 : 1);
        backend.AddEvent(new SmEvent(SmEventType.MouseWheel)  { wheel = wheel });
        element.InvalidateGui();
    }
    
    private Vector2 GetPosition(Point point)
    {
        var canvasSize = element.CanvasSize;
        var x = point.X * canvasSize.Width  / element.ActualWidth; 
        var y = point.Y * canvasSize.Height / element.ActualHeight;
        return new Vector2((float)x, (float)y);
    }
    
    private static SmMouseButton GetButton(MouseButton button)
    {
        return button switch {
            MouseButton.Left        => SmMouseButton.Left,
            MouseButton.Right       => SmMouseButton.Right,
            MouseButton.Middle      => SmMouseButton.Middle,
            MouseButton.XButton1    => SmMouseButton.X1,
            MouseButton.XButton2    => SmMouseButton.X2,
            _                       => default
        };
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


