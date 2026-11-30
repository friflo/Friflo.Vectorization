#if ANDROID

using Android.App;
using Android.OS;
using Android.Views;
using Microsoft.Maui.Controls;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MAUI;

public sealed partial class MauiClientAction
{
    private static void ApplyFullscreenPlatform(Microsoft.Maui.Controls.Window window, bool fullscreen)
    {
        if (window.Handler?.PlatformView is not Android.Views.View platformView) {
            return;
        }
        var activity = platformView.Context as Activity ?? Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
        if (activity?.Window == null) {
            return;
        }
        SetAndroidFullscreen(activity.Window, fullscreen);
    }

    private static void SetAndroidFullscreen(Android.Views.Window androidWindow, bool fullscreen)
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.R) {
            // Use WindowInsetsController on Android 11+ (API 30+) to show or hide system bars
            var controller = androidWindow.InsetsController;
            if (controller == null) {
                return;
            }
            if (fullscreen) {
                controller.Hide(WindowInsets.Type.SystemBars());
                controller.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
            }
            else {
                controller.Show(WindowInsets.Type.SystemBars());
            }
        }
        else {
#pragma warning disable CS0618
            // Legacy system UI flags for Android 10 and below
            var decorView = androidWindow.DecorView;
            if (fullscreen) {
                decorView.SystemUiVisibility = StatusBarVisibility.Hidden;
            }
            else {
                decorView.SystemUiVisibility = StatusBarVisibility.Visible;
            }
#pragma warning restore CS0618
        }
    }
}

#endif