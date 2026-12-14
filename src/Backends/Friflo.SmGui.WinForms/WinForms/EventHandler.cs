using System;
using System.Windows.Forms;
using Friflo.SmGui.Runtime;


// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinForms;


internal sealed class WinFormsEventHandler : SmRuntimeEventHandler
{
    private readonly Form form;
    
    internal WinFormsEventHandler(SkiaGuiControl control) {
        var controlForm = control.FindForm();
        form = controlForm ?? throw new NullReferenceException(nameof(controlForm));
        form.HandleCreated += (_, __) => ProcessEvents();
    }
        
    protected override void OnNotifyEventReady() {
        if (form.IsHandleCreated) {
            form.BeginInvoke(ProcessEvents);
        }
    }
}