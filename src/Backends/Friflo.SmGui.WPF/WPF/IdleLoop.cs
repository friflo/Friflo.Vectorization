using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WPF;


public sealed class WpfIdleLoop : IDisposable
{
    private readonly    FrameworkElement    element;
    private readonly    Action              stepFrame;
    private             bool                isAttached;

    public WpfIdleLoop(FrameworkElement element, Action stepFrame)
    {
        this.element = element;
        this.stepFrame = stepFrame;
    }

    public void Attach()
    {
        if (isAttached) {
            return;
        }
        // Run frame steps on the WPF UI thread when the dispatcher queue is idle
        ComponentDispatcher.ThreadIdle += OnThreadIdle;
        isAttached = true;
    }

    public void Detach()
    {
        if (!isAttached) {
            return;
        }
        ComponentDispatcher.ThreadIdle -= OnThreadIdle;
        isAttached = false;
    }

    public void Dispose()
    {
        Detach();
    }

    private void OnThreadIdle(object? sender, EventArgs e)
    {
        // Yield immediately when new Win32/WPF messages arrive so input stays responsive
        while (isAttached && element.IsLoaded && element.IsVisible && element.ActualWidth > 0 && element.ActualHeight > 0 && AppStillIdle()) {
            stepFrame();
        }
    }
    
    private static bool AppStillIdle()
    {
        return !PeekMessage(out _, IntPtr.Zero, 0, 0, 0);
    }

    [DllImport("user32.dll")]
    private static extern bool PeekMessage(out NativeMessage lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);

#pragma warning disable CS0649 // Field is never assigned to, and will always have its default value
    private struct NativeMessage
    {
        public IntPtr   handle;
        public uint     msg;
        public IntPtr   wParam;
        public IntPtr   lParam;
        public uint     time;
        public Point    point;
    }
}