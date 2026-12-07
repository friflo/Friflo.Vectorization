// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


using System;
using System.Windows.Forms;

// ReSharper disable UseNullPropagation
// ReSharper disable MergeIntoPattern
// ReSharper disable SuggestVarOrType_BuiltInTypes
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.WinForms;


[Public]
// Note: not sealed by intention. Application may extend with custom commands
public class WinFormsClientAction : ClientAction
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
        form.BeginInvoke(() => ApplyDisplayMode(form, mode));
    }

    public override void SetWindowTitle(ReadOnlySpan<char> value)
    {
        var form = control.FindForm();
        if (form == null) {
            return;
        }
        form.Text = value.ToString();
    }

    public override void CloseWindow()
    {
        var form = control.FindForm();
        if (form == null) {
            return;
        }
        form.BeginInvoke(form.Close);
    }

    private static void ApplyDisplayMode(Form form, SmDisplayMode mode)
    {
        if (mode == SmDisplayMode.Fullscreen) {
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


