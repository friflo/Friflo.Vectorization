// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Avalonia.Threading;
using Friflo.SmGui.Runtime;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Avalonia;

internal sealed class AvaloniaEventHandler : SmRuntimeEventHandler
{
    protected override void OnNotifyEventReady() {
        Dispatcher.UIThread.Post(ProcessEvents);
    }
}