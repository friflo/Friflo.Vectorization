// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.



using System;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable ConvertClosureToMethodGroup
// ReSharper disable UseNullPropagation
// ReSharper disable SuggestVarOrType_BuiltInTypes
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.WinUI;


// Note: not sealed by intention. Application may extend with custom commands
public class WinUiClientAction : ClientAction
{
    private readonly FrameworkElement element;

    public WinUiClientAction(FrameworkElement element)
    {
        this.element = element;        
    }
    
    /*
    public Window? GetWindow()
    {
        var windows = ApplicationHelper.Windows;
        var xamlRoot = element.XamlRoot;
        if (xamlRoot != null) {
            foreach (var window in windows) {
                if (window.Content?.XamlRoot == xamlRoot) {
                    return window;
                }
            }
        }
        // Fallback if XamlRoot is not attached yet or window content differs.
        foreach (var window in ApplicationHelper.Windows) {
            return window;
        }
        return null;
    }
    
    public DispatcherQueue? GetDispatcherQueue() {
        return element.DispatcherQueue ?? DispatcherQueue.GetForCurrentThread();
    }

    public override void SetDisplayMode(SmDisplayMode mode)
    {
        var appWindow = GetWindow()?.AppWindow;
        if (appWindow == null) {
            return;
        }
        var queue = GetDispatcherQueue();
        queue?.TryEnqueue(() => ApplyDisplayMode(mode, appWindow));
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
        var appWindow = GetWindow()?.AppWindow;
        if (appWindow == null) {
            return;
        }
        appWindow.Title = value.ToString();
    }

    public override void CloseWindow()
    {
        var window = GetWindow();
        if (window == null) {
            return;
        }
        var queue = GetDispatcherQueue();
        queue?.TryEnqueue(() => window.Close());
    }
    */
}


