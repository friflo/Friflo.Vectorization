// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

// ReSharper disable CheckNamespace

using Friflo.SmGui.Runtime;

namespace Friflo.SmGui.MAUI;

internal sealed class MauiEventHandler : SmRuntimeEventHandler
{
    private readonly SkiaGuiView view;
    
    internal MauiEventHandler(SkiaGuiView view) {
        this.view = view;
    }
        
    protected override void OnNotifyEventReady() {
        var window = view.Window;
        window?.Dispatcher.Dispatch(ProcessEvents);
    }
}