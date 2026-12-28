// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Threading;
using Friflo.SmGui.Runtime;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;

internal sealed class UnityEventHandler : SmRuntimeEventHandler
{
    private readonly SynchronizationContext context;

    internal UnityEventHandler() {
        // Capture Unity's main-thread synchronization context on Awake.
        context = SynchronizationContext.Current ?? throw new NullReferenceException(nameof(SynchronizationContext.Current));
    }

    protected override void OnNotifyEventReady()
    {
        context.Post(_ => ProcessEvents(), null);
    }
}