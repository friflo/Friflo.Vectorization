using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// ReSharper disable MergeIntoPattern
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinForms;

public sealed class WinFormsIdleLoop : IDisposable
{
    private readonly    Control control;
    private readonly    Action  stepFrame;
    private             bool    isAttached;

    public WinFormsIdleLoop(Control control, Action stepFrame)
    {
        this.control    = control;
        this.stepFrame  = stepFrame;
    }

    public void Attach()
    {
        if (isAttached) {
            return;
        }
        // Drive the main-thread render loop when the UI message queue is idle
        Application.Idle += OnApplicationIdle;
        isAttached = true;
    }

    public void Detach()
    {
        if (!isAttached) {
            return;
        }
        Application.Idle -= OnApplicationIdle;
        isAttached = false;
    }

    public void Dispose()
    {
        Detach();
    }

    private void OnApplicationIdle(object? sender, EventArgs e)
    {
        // Yield as soon as new Windows messages arrive so UI input stays responsive
        while (isAttached && control.IsHandleCreated && control.Visible && !control.IsDisposed && AppStillIdle()) {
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