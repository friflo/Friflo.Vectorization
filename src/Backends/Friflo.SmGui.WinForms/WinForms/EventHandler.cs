using System;
using System.Windows.Forms;
using Friflo.SmGui.Runtime;


// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinForms;


internal sealed class WinFormsEventHandler : SmRuntimeEventHandler
{
    private readonly SkiaGuiControl control;
    
    internal WinFormsEventHandler(SkiaGuiControl control) {
        this.control = control;
    }
        
    protected override void OnNotifyEventReady() {
        control.BeginInvoke(ProcessEvents);
    }
}