// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Http;


public sealed class SmSignalPeer
{
    public              SmSignalApp?    connectApp;     // an app a client wants to connect
    public              SmSignalApp?    app;            // the app that clients can connect
    public   readonly   DateTime        registered;
    public   readonly   string          connection;
    internal readonly   WebSocket       webSocket;
    internal readonly   string          remoteEndpoint;
    
    public   override   string      ToString() => $"{(connectApp == null ? "App" : "Client")}  conn: {connection}";
    

    internal SmSignalPeer(WebSocket webSocket, string connection, string remoteEndpoint)
    {
        this.webSocket      = webSocket;
        this.connection     = connection;
        this.remoteEndpoint = remoteEndpoint;
        registered          = DateTime.Now;
    }
    
    internal async Task SendAsync(ReadOnlyMemory<byte> payload, CancellationToken cancellationToken = default)
    {
        if (webSocket.State == WebSocketState.Open)
        {
            await webSocket.SendAsync(payload, WebSocketMessageType.Text, true, cancellationToken);
        }
    }
}