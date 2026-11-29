// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

// ReSharper disable SuggestVarOrType_BuiltInTypes
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Uno;


public sealed class UnoClientAction : ClientAction
{
    private readonly Window window;
    private readonly AppWindow? appWindow;

    public UnoClientAction(Window window)
    {
        this.window = window;
        appWindow = window.AppWindow;
    }

    public override void SetDisplayMode(SmDisplayMode mode)
    {
        if (appWindow == null) {
            return;
        }
        try {
            switch (mode) {
                case SmDisplayMode.Fullscreen:
                    if (appWindow.Presenter.Kind != AppWindowPresenterKind.FullScreen) {
                        appWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
                    }
                    break;
                case SmDisplayMode.Windowed:
                    if (appWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen) {
                        appWindow.SetPresenter(AppWindowPresenterKind.Default);
                    }
                    break;
            }
        }
        catch (NotImplementedException) {
            // Some non-desktop or web targets do not support presenter switching
        }
        catch (PlatformNotSupportedException) {
            // Ignore unsupported display mode changes on restricted targets
        }
    }

    public override void SetWindowTitle(ReadOnlySpan<char> value)
    {
        var title = value.ToString();
        if (appWindow != null) {
            try {
                appWindow.Title = title;
                return;
            }
            catch (NotImplementedException) {
                // Fall back to Window.Title if AppWindow.Title is not implemented
            }
        }
        window.Title = title;
    }

    public override void CloseWindow()
    {
        if (appWindow != null) {
            try {
                appWindow.Destroy();
                return;
            }
            catch (NotImplementedException) {
                // Fall back to Window.Close() when AppWindow.Destroy is unavailable
            }
            catch (PlatformNotSupportedException) {
                // Fall back to Window.Close() on targets without window destruction
            }
        }
        window.Close();
    }
}


