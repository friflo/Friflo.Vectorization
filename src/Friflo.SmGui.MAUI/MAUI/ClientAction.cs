using System;
using Microsoft.Maui.Controls;

// ReSharper disable UseNullPropagation
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MAUI;


public sealed class MauiClientAction : ClientAction
{
    private readonly VisualElement element;

    public MauiClientAction(VisualElement element)
    {
        this.element = element;
    }

    public override void SetDisplayMode(SmDisplayMode mode)
    {
        var window = element.Window;
        if (window == null) {
            return;
        }

        switch (mode) {
            case SmDisplayMode.Fullscreen:
                SetFullscreen(window, true);
                break;
            case SmDisplayMode.Windowed:
                SetFullscreen(window, false);
                break;
        }
    }

    public override void SetWindowTitle(ReadOnlySpan<char> value)
    {
        var window = element.Window;
        if (window == null) {
            return;
        }
        var title = value.ToString();
        window.Dispatcher.Dispatch(() => window.Title = title);
    }

    /// Called from <see cref="SmGuiApp.RenderApp"/>, so defer execution to the UI message loop.
    public override void CloseWindow()
    {
        var window = element.Window;
        if (window == null) {
            return;
        }
        window.Dispatcher.Dispatch(() => Application.Current?.CloseWindow(window));
    }

    /// Called from <see cref="SmGuiApp.RenderApp"/>, so defer execution to the UI message loop.
    private static void SetFullscreen(Window window, bool fullscreen)
    {
        // Ensure window mode changes run on the UI thread
        window.Dispatcher.Dispatch(() => ApplyFullscreenPlatform(window, fullscreen));
    }

    private static void ApplyFullscreenPlatform(Window window, bool fullscreen)
    {
#if WINDOWS
        if (window.Handler?.PlatformView is Microsoft.UI.Xaml.Window winUiWindow) {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(winUiWindow);
            var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
            var appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);
            var targetKind = fullscreen
                ? Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen
                : Microsoft.UI.Windowing.AppWindowPresenterKind.Overlapped;
            if (appWindow.Presenter.Kind != targetKind) {
                appWindow.SetPresenter(targetKind);
            }
        }
#elif MACCATALYST
        if (window.Handler?.PlatformView is UIKit.UIWindow uiWindow) {
            var rootVc = uiWindow.RootViewController;
            if (fullscreen && rootVc?.PresentedViewController == null) {
                // Enter full screen on Mac Catalyst via window scene / view controller if needed
            }
        }
#endif
    }
}