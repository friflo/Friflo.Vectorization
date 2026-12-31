// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Windows.Threading;
using Friflo.SmGui.Runtime;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WPF;


internal sealed class WpfEventHandler : SmRuntimeEventHandler
{
    private readonly Dispatcher dispatcher;
    
    internal WpfEventHandler() {
        dispatcher = Dispatcher.CurrentDispatcher;
    }
        
    protected override void OnNotifyEventReady() {
        dispatcher.BeginInvoke(ProcessEvents);
    }
}