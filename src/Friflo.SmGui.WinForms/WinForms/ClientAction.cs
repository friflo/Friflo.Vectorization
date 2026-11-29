// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


using System;
using System.Windows.Forms;

// ReSharper disable MergeIntoPattern
// ReSharper disable SuggestVarOrType_BuiltInTypes
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.WinForms;


[Public]
public sealed class WinFormsClientAction : ClientAction
{
    private readonly Control control;

    public WinFormsClientAction(Control control)
    {
        this.control = control;
    }

    public override void SetDisplayMode(SmDisplayMode mode)
    {
        var form = control.FindForm();
        if (form == null) {
            return;
        }

        switch (mode) {
            case SmDisplayMode.Fullscreen:
                SetFullscreen(form, true);
                break;
            case SmDisplayMode.Windowed:
                SetFullscreen(form, false);
                break;
        }
    }

    public override void SetWindowTitle(ReadOnlySpan<char> value)
    {
        var form = control.FindForm();
        if (form == null) {
            return;
        }

        var title = value.ToString();
        if (form.InvokeRequired) {
            // Marshal title updates to the UI thread when invoked off-thread
            form.BeginInvoke(() => form.Text = title);
            return;
        }
        form.Text = title;
    }

    public override void CloseWindow()
    {
        var form = control.FindForm();
        if (form == null) {
            return;
        }

        if (form.InvokeRequired) {
            // Request form close on the UI thread
            form.BeginInvoke(form.Close);
            return;
        }
        form.Close();
    }

    private static void SetFullscreen(Form form, bool fullscreen)
    {
        if (form.InvokeRequired) {
            // Ensure window style and bounds changes run on the UI thread
            form.BeginInvoke(() => SetFullscreen(form, fullscreen));
            return;
        }

        if (fullscreen) {
            if (form.FormBorderStyle == FormBorderStyle.None && form.WindowState == FormWindowState.Maximized) {
                return;
            }
            // Switch to borderless maximized mode covering the active display
            form.SuspendLayout();
            form.FormBorderStyle = FormBorderStyle.None;
            form.WindowState = FormWindowState.Maximized;
            form.ResumeLayout(true);
        }
        else {
            if (form.FormBorderStyle != FormBorderStyle.None && form.WindowState == FormWindowState.Normal) {
                return;
            }
            // Restore standard window chrome and normal state
            form.SuspendLayout();
            form.FormBorderStyle = FormBorderStyle.Sizable;
            form.WindowState = FormWindowState.Normal;
            form.ResumeLayout(true);
        }
    }
}


