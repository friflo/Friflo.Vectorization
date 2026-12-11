using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Friflo.SmGui.Runtime;

// ReSharper disable MergeIntoPattern
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinForms;


internal sealed class WinFormsEventHandler : SmRuntimeEventHandler
{
    private readonly SkiaGuiControl control;
    
    internal WinFormsEventHandler(SkiaGuiControl control) {
        this.control = control;
    }
        
    protected override void OnNotifyEventReady() {
        var form = control.FindForm();
        if (form == null) {
            return;
        }
        form.BeginInvoke(ProcessEvents);
    }
}


public sealed class WinFormsIdleLoop : IDisposable
{
    private readonly    SkiaGuiControl  control;
    private             bool            isAttached;

    public WinFormsIdleLoop(SkiaGuiControl control)
    {
        this.control = control;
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
        if (isAttached && control.IsHandleCreated && !control.IsDisposed) {
            control.OnIdle();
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