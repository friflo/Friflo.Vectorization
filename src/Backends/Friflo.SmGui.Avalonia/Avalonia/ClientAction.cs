// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Avalonia.Controls;
using Avalonia.Threading;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Avalonia;

// Note: not sealed by intention. Application may extend with custom commands
public class AvaloniaClientAction : ClientAction
{
    private readonly Control control;

    public AvaloniaClientAction(Control control) {
        this.control = control;
    }
    
    private Window? GetWindow() => TopLevel.GetTopLevel(control) as Window;

    public override void SetDisplayMode(SmDisplayMode mode)
    {
        var window = GetWindow();
        if (window == null) {
            return;
        }
        switch (mode) {
            case SmDisplayMode.Fullscreen:
                if (window.WindowState != WindowState.FullScreen) {
                    Dispatcher.UIThread.Post(() => {
                        window.WindowState = WindowState.FullScreen;
                    });
                    
                }
                break;
            case SmDisplayMode.Windowed:
                if (window.WindowState == WindowState.FullScreen) {
                    Dispatcher.UIThread.Post(() => {
                        window.WindowState = WindowState.Normal;
                    });
                }
                break;
        }
    }

    public override void SetWindowTitle(ReadOnlySpan<char> value)
    {
        GetWindow()?.Title = value.ToString();
    }

    public override void CloseWindow()
    {
        var window = GetWindow();
        if (window == null) {
            return;
        }
        // Defer closing outside the active render/input pass
        Dispatcher.UIThread.Post(window.Close);
    }
}

