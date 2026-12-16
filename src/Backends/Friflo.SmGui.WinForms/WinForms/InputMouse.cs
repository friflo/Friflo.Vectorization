// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Numerics;
using System.Windows.Forms;

// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinForms;


[Public]
public class WinFormsInputMouse : IDisposable
{
    private readonly    SkiaGuiControl  control;
    private readonly    SmGuiBackend    backend;
    private             MouseCursor     mouseCursor;
    
    internal WinFormsInputMouse(SkiaGuiControl control, SmGuiBackend backend) {
        this.control = control;
        this.backend = backend;
        control.MouseDown   += MouseDown;
        control.MouseUp     += MouseUp;
        control.MouseMove   += MouseMove;
        control.MouseWheel  += MouseWheel;
    }
    
    public void Dispose() {
        control.MouseDown   -= MouseDown;
        control.MouseUp     -= MouseUp;
        control.MouseMove   -= MouseMove;
        control.MouseWheel  -= MouseWheel;
    }
    
    private void MouseDown(object? sender, MouseEventArgs e) {
        var loc     = e.Location;
        var button = GetButton(e.Button);
        backend.AddEvent(new SmEvent(SmEventType.MouseButtonDown, button, new Vector2(loc.X, loc.Y)));
        control.InvalidateGui();
    }
    
    private void MouseUp(object? sender, MouseEventArgs e) {
        var loc     = e.Location;
        var button  = GetButton(e.Button);
        backend.AddEvent(new SmEvent(SmEventType.MouseButtonUp, button, new Vector2(loc.X, loc.Y)));
        control.InvalidateGui();
    }
    
    private void MouseMove(object? sender, MouseEventArgs e) {
        
        var loc = e.Location;
        backend.AddEvent(new SmEvent(SmEventType.MouseMotion, new Vector2(loc.X, loc.Y)));
        control.InvalidateGui();
    }
    
    private void MouseWheel(object? sender, MouseEventArgs e) {
        var wheel = new Vector2(0, e.Delta <  0 ? -1 : 1);
        backend.AddEvent(new SmEvent(SmEventType.MouseWheel)  { wheel = wheel });
        control.InvalidateGui();
    }
    
    private static SmMouseButton GetButton(MouseButtons buttons)
    {
        return buttons switch {
            MouseButtons.Left       => SmMouseButton.Left,
            MouseButtons.Right      => SmMouseButton.Right,
            MouseButtons.Middle     => SmMouseButton.Middle,
            MouseButtons.XButton1   => SmMouseButton.X1,
            MouseButtons.XButton2   => SmMouseButton.X2,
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

