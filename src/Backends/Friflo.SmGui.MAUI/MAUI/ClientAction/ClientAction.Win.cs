#if WINDOWS

using Microsoft.Maui.Controls;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MAUI;


public sealed partial class MauiClientAction
{
    private static void ApplyFullscreenPlatform(Window window, bool fullscreen)
    {

        if (window.Handler?.PlatformView is Microsoft.UI.Xaml.Window winUiWindow) {
            var appWindow = winUiWindow.AppWindow;
            var targetKind = fullscreen
                ? Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen
                : Microsoft.UI.Windowing.AppWindowPresenterKind.Overlapped;
            if (appWindow.Presenter.Kind != targetKind) {
                appWindow.SetPresenter(targetKind);
            }
        }
    }
}

#endif