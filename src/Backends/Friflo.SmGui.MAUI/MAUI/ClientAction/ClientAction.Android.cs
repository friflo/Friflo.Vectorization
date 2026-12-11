#if ANDROID

using System;
using System.Runtime.Versioning;
using Android.App;
using Android.Views;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MAUI;


public sealed partial class MauiClientAction
{
    private static void ApplyFullscreenPlatform(Microsoft.Maui.Controls.Window window, bool fullscreen)
    {
        if (window.Handler?.PlatformView is not View platformView) {
            return;
        }
        var activity = platformView.Context as Activity ?? Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
        if (activity?.Window == null) {
            return;
        }
        SetAndroidFullscreen(activity.Window, fullscreen);
    }

    private static void SetAndroidFullscreen(Window androidWindow, bool fullscreen)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(30)) {
            SetAndroidFullscreenApi30(androidWindow, fullscreen);
        }
        else {
            SetAndroidFullscreenLegacy(androidWindow, fullscreen);
        }
    }

    [SupportedOSPlatform("android30.0")]
    private static void SetAndroidFullscreenApi30(Window androidWindow, bool fullscreen)
    {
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

    [UnsupportedOSPlatform("android30.0")]
    private static void SetAndroidFullscreenLegacy(Window androidWindow, bool fullscreen)
    {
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

#endif