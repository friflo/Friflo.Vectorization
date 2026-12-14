// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


using System;
using Friflo.SmGui.Runtime;
using Microsoft.Maui.Dispatching;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MAUI;

internal sealed class MauiEventHandler : SmRuntimeEventHandler
{
    private readonly IDispatcher dispatcher;
    
    internal MauiEventHandler() {
        dispatcher = Dispatcher.GetForCurrentThread() ?? throw new NullReferenceException(nameof(dispatcher));
    }
        
    protected override void OnNotifyEventReady() {
        dispatcher.Dispatch(ProcessEvents);
    }
}