// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Session;


internal sealed class GuiBatch : SmBatch
{
    internal GuiBatch(SessionId sessionId, SmGuiBackend backend, GuiHost host, int maxVertices, SessionTimer timer)
        : base(sessionId, backend, host, maxVertices, timer)
    {
    }

    protected internal override void InitBatch() { }
    
    internal void DrawCommandList()
    {
        EndBatch();
    }
}
