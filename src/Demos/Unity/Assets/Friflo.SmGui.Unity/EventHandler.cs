// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using System;
using System.Threading;
using Friflo.SmGui.Runtime;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;

internal sealed class UnityEventHandler : SmRuntimeEventHandler
{
    private SynchronizationContext? context;

    protected override void OnNotifyEventReady()
    {
        // cannot initialize context in constructor. SynchronizationContext.Current is null
        context = SynchronizationContext.Current ?? throw new NullReferenceException(nameof(SynchronizationContext.Current));
        context.Post(_ => ProcessEvents(), null);
    }
}