// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

// ReSharper disable CheckNamespace

using Friflo.SmGui.Runtime;
using Microsoft.UI.Dispatching;

namespace Friflo.SmGui.Uno;

internal sealed class UnoEventHandler : SmRuntimeEventHandler
{
    private readonly DispatcherQueue? dispatcherQueue;
    
    internal UnoEventHandler(SkiaGuiControl control) {
        dispatcherQueue = control.DispatcherQueue;
    }
        
    protected override void OnNotifyEventReady() {
        dispatcherQueue?.TryEnqueue(ProcessEvents);
    }
}