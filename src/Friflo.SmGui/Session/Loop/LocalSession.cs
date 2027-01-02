// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Threading;
using System.Threading.Tasks;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Session;


internal sealed class LocalSession : SmSession
{
    internal LocalSession(SmClient client, GuiHost host, SessionKeys keys) : base(client, host, keys) { }

    protected internal override SmBatch         Batch   => throw new NotImplementedException();
    
    internal override           void            ProcessInput(ReadOnlySpan<byte> input) { }
    internal override           SmSendMessage   ProcessUI(in AssetResources resources) {
        isDirty = false;
        return default;
    }
}

internal sealed class LocalClient : SmClient
{
    private readonly LocalHost? localHost;
    
    internal LocalClient(SmSessionLoop loop)
        : base(loop)
    {
        localHost = loop.localHost;
    }

    public override UiType UiType => UiType.NativeGui;
    
    protected internal override ValueTask<int>  SendAsync(SmSendMessage message, CancellationToken cancellationToken) => default;
    
    protected internal override int Send(SmSendMessage message) {
        localHost?.InvalidateLocalView();
        return 0;
    }

    protected internal override void SendCommand(SmSendCommand command) { }

    public override void Dispose() { }
}

