// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Windows;

// ReSharper disable UseNullPropagation
// ReSharper disable SuggestVarOrType_BuiltInTypes
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.WPF;


// Note: not sealed by intention. Application may extend with custom commands
public class WpfClientAction : ClientAction
{
    private readonly    FrameworkElement    element;
    private             WindowStyle         previousWindowStyle = WindowStyle.SingleBorderWindow;
    private             WindowState         previousWindowState = WindowState.Normal;
    private             ResizeMode          previousResizeMode  = ResizeMode.CanResize;
    private             bool                isFullscreen;

    public WpfClientAction(FrameworkElement element)
    {
        this.element = element;
    }

    public override void SetDisplayMode(SmDisplayMode mode)
    {
        var window = GetWindow();
        if (window == null) {
            return;
        }
        window.Dispatcher.BeginInvoke(() => ApplyDisplayMode(window, mode));
    }
    
    private void ApplyDisplayMode(Window window, SmDisplayMode mode)
    {
        switch (mode) {
            case SmDisplayMode.Fullscreen:
                if (!isFullscreen) {
                    previousWindowStyle = window.WindowStyle;
                    previousWindowState = window.WindowState;
                    previousResizeMode  = window.ResizeMode;
                    window.WindowStyle  = WindowStyle.None;
                    window.ResizeMode   = ResizeMode.NoResize;
                    window.WindowState  = WindowState.Maximized;
                    isFullscreen        = true;
                }
                break;
            case SmDisplayMode.Windowed:
                if (isFullscreen) {
                    window.WindowStyle  = previousWindowStyle;
                    window.ResizeMode   = previousResizeMode;
                    window.WindowState  = previousWindowState;
                    isFullscreen        = false;
                }
                break;
        }
    }

    public override void SetWindowTitle(ReadOnlySpan<char> value)
    {
        var window = GetWindow();
        window?.Title = value.ToString();
    }

    public override void CloseWindow()
    {
        var window = GetWindow();
        if (window == null) {
            return;
        }
        window.Dispatcher.BeginInvoke(window.Close);
    }

    private Window? GetWindow()
    {
        return Window.GetWindow(element);
    }
}


