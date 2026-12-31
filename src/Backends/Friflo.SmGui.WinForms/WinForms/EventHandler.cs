// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Friflo.SmGui.Runtime;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinForms;


internal sealed class WinFormsEventHandler : SmRuntimeEventHandler
{
    private readonly SkiaGuiControl control;
    
    internal WinFormsEventHandler(SkiaGuiControl control) {
        this.control = control;
        control.HandleCreated += (_, _) => ProcessEvents(); 
    }
        
    protected override void OnNotifyEventReady() {
        if (control.IsHandleCreated) {
            control.BeginInvoke(ProcessEvents);
        }
    }
}