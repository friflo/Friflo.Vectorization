#if MACCATALYST || IOS

using System;
using System.Runtime.InteropServices;
using Microsoft.Maui.Controls;

// ReSharper disable InconsistentNaming
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MAUI;

public sealed partial class MauiClientAction
{
    private const ulong NSWindowStyleMaskFullScreen = 1UL << 14;

    private static void ApplyFullscreenPlatform(Window window, bool fullscreen)
    {
        if (window.Handler?.PlatformView is UIKit.UIWindow) {
            SetMacFullscreen(fullscreen);
        }
    }

    private static void SetMacFullscreen(bool fullscreen)
    {
        // Query NSApplication.sharedApplication.keyWindow via Objective-C runtime
        var nsAppClass = objc_getClass("NSApplication");
        var sharedApp = objc_msgSend_IntPtr(nsAppClass, sel_registerName("sharedApplication"));
        var keyWindow = objc_msgSend_IntPtr(sharedApp, sel_registerName("keyWindow"));
        if (keyWindow == IntPtr.Zero) {
            return;
        }

        // Check current fullscreen state via NSWindow.styleMask before toggling
        var styleMask = objc_msgSend_ULong(keyWindow, sel_registerName("styleMask"));
        var isFullScreen = (styleMask & NSWindowStyleMaskFullScreen) != 0;
        if (isFullScreen != fullscreen) {
            objc_msgSend_Void_IntPtr(keyWindow, sel_registerName("toggleFullScreen:"), IntPtr.Zero);
        }
    }

    [DllImport("/usr/lib/libobjc.A.dylib")]
    private static extern IntPtr objc_getClass(string name);

    [DllImport("/usr/lib/libobjc.A.dylib")]
    private static extern IntPtr sel_registerName(string name);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern IntPtr objc_msgSend_IntPtr(IntPtr receiver, IntPtr selector);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern ulong objc_msgSend_ULong(IntPtr receiver, IntPtr selector);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_Void_IntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1);
}

#endif