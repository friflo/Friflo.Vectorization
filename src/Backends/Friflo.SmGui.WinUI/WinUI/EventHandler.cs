// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Friflo.SmGui.Runtime;
using Microsoft.UI.Dispatching;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WinUI;

internal sealed class WinUiEventHandler : SmRuntimeEventHandler
{
    private readonly DispatcherQueue dispatcherQueue;
    
    internal WinUiEventHandler(SkiaGuiControl control) {
        dispatcherQueue = control.DispatcherQueue;
    }
        
    protected override void OnNotifyEventReady() {
        if (!dispatcherQueue.TryEnqueue(ProcessEvents)) {
            throw new InvalidOperationException("failed to enqueue event on DispatcherQueue");
        }
    }
}