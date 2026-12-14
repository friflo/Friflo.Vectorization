// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

// ReSharper disable ConvertConstructorToMemberInitializers
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable ConvertClosureToMethodGroup
// ReSharper disable UseNullPropagation
// ReSharper disable SuggestVarOrType_BuiltInTypes
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.WinUI;


/// <summary>
/// Requires the main <see cref="Window"/> to be set during application startup,
/// for example by calling <see cref="SetMainWindow"/> inside <see cref="Application.OnLaunched"/>.
/// </summary>
// Note: not sealed by intention. Application may extend with custom commands
public class WinUiClientAction : ClientAction
{
    private static      Window?         _window;
    private readonly    DispatcherQueue dispatcherQueue;
    
    public static void SetMainWindow(Window window) {
        _window = window;
    }

    public WinUiClientAction()
    {
        dispatcherQueue = DispatcherQueue.GetForCurrentThread();        
    }
    
    public override void SetDisplayMode(SmDisplayMode mode)
    {
        var appWindow = _window?.AppWindow;
        if (appWindow == null) {
            return;
        }
        dispatcherQueue.TryEnqueue(() => ApplyDisplayMode(mode, appWindow));
    }
    
    private static void ApplyDisplayMode(SmDisplayMode mode, AppWindow appWindow)
    {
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
        _window?.Title = value.ToString();
    }

    public override void CloseWindow()
    {
        if (_window == null) {
            return;
        }
        dispatcherQueue.TryEnqueue(() => _window.Close());
    }
}


