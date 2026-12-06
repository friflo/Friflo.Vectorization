// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Friflo.SmGui.Session;


// ReSharper disable EmptyConstructor
// ReSharper disable InconsistentNaming
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Http;


internal record struct SignalMessage(string type, string? app, string? connection, string? sdpOrCandidate, int? sessions = null)
{
    public override string ToString() => $"[{type}]  app: {app}  conn: {connection}";
    
    internal static bool TryParse(ReadOnlySpan<byte> buffer, out SignalMessage message)
    {
        try {
            message = JsonSerializer.Deserialize(buffer, SignalingJson.Default.SignalMessage);
            return true;
        }
        catch (JsonException) {
            message = default;
            return false;
        }
    }
}

public sealed class SmSignalApp
{
    public   readonly   string          name;
    public   readonly   string          url;
    public   readonly   DateTime        registered;
    public              bool            Online          => online;
    public              int             SessionCount    => sessionCount;
    
    internal readonly   SmSignalPeer    peer;
    internal            bool            online;
    internal            int             sessionCount;

    public   override   string          ToString() => name;

    internal SmSignalApp(SmSignalPeer peer, string name, string url) {
        this.name   = name;
        this.peer   = peer;
        this.url    = url;
        online      = true;
        registered  = DateTime.Now;
    }
}


/// <summary> Single <see cref="SmSignaling"/> instance is shared by all sessions. </summary>
public sealed class SmSignaling
{
    public   readonly   ConcurrentDictionary<string, SmSignalApp>   apps    = [];
    public   readonly   ConcurrentDictionary<string, SmSignalPeer>  clients = [];
    private             int                                         instanceSeq;
    /// <summary>
    /// This action is invoked from arbitrary threads if apps or clients are added or removed. <br/>
    /// If connected to a UI it should call <see cref="SmSessionLoop.SetAppDirty"/>.
    /// </summary>
    public              Action?                                     StateChanged;


    public SmSignaling() { }
    
    internal void SetDirty()
    {
        StateChanged?.Invoke();
    }
    
    private void SetAppSessionCount(SmSignalPeer peer, in SignalMessage message)
    {
        var app = peer.app;
        if (app == null || message.sessions == null) {
            return;
        }
        var curCount = app.sessionCount;
        app.sessionCount = message.sessions.Value;
        if  (curCount != app.sessionCount) {
            SetDirty();
        }
    }
    
    internal async Task ProcessMessageAsync(SmSignalPeer peer, ReadOnlyMemory<byte> buffer)
    {
        if (!SignalMessage.TryParse(buffer.Span, out var message)) {
            return;
        }

        switch (message.type)
        {
            // ---------------------------------- called by:  apps ----------------------------------
            case "register":
                if (!string.IsNullOrEmpty(message.app)) {
                    var instance = message.sdpOrCandidate;
                    var app = message.app;
                    if (instance == "auto") {
                        instance = $"{++instanceSeq}";
                    }
                    var appId = instance == null ? app : $"{app}.{instance}";
                    Console.WriteLine($"Register app: {peer.remoteEndpoint}  -  '{appId}'");
                    var signalApp = peer.app = new SmSignalApp(peer, appId, $"?app={appId}");
                    apps[appId] = signalApp;
                    SetAppSessionCount(peer, message);
                    SetDirty();
                    
                    var msg = new SignalMessage("RegisterResponse", appId, peer.connection, "registered");
                    var errorResponse = JsonSerializer.SerializeToUtf8Bytes(msg, SignalingJson.Default.SignalMessage);
                    await peer.SendAsync(errorResponse);
                }
                break;
            case "stats":
                SetAppSessionCount(peer, message);
                break;

            // ---------------------------------- called by:  clients ----------------------------------
            case "connect":
                if (!string.IsNullOrEmpty(message.app)) {
                    string result;
                    if (apps.TryGetValue(message.app, out var guiApp))
                    {
                        peer.connectApp = guiApp;
                        if (guiApp.online) {
                            clients[peer.connection] = peer;
                            SetDirty();
                            result = "found";
                        } else {
                            result = "offline";
                        }
                    } else {
                        result = "not-found";
                    }
                    var msg = new SignalMessage("ConnectResponse", message.app, peer.connection, result);
                    var errorResponse = JsonSerializer.SerializeToUtf8Bytes(msg, SignalingJson.Default.SignalMessage);
                    await peer.SendAsync(errorResponse);
                    Console.WriteLine($"Connecting app: '{message.app}'  {result}");
                }
                break;
            case "close":
                // close Client signaling webSocket. P2P Data Channel was opened
                SetAppSessionCount(peer, message);
                
                if (message.connection != null) {
                    if (clients.TryRemove(message.connection, out var signalPeer)) {
                        SetDirty();
                        await signalPeer.webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
                    }
                }
                break;

            // ---------------------------------- called by:  peers (apps / clients) ----------------------------------
            case "offer":
            case "answer":
            case "candidate":
                var sender = peer;
                // Case 1: Sender is a Client forwarding an offer or candidate to the App
                if (sender.connectApp != null && sender != sender.connectApp.peer)
                {
                    var routeMessage    = message with { connection =  sender.connection };
                    var routeBuffer     = JsonSerializer.SerializeToUtf8Bytes(routeMessage, SignalingJson.Default.SignalMessage);
                    await sender.connectApp.peer.SendAsync(routeBuffer);
                }
                // Case 2: Sender is an App forwarding an answer or candidate back to the Client
                else
                {
                    SetAppSessionCount(peer, message);
                    
                    if (message.connection != null) {
                        if (clients.TryGetValue(message.connection, out var signalPeer)) {
                            await signalPeer.SendAsync(buffer);
                        }
                    }
                }
                break;
        }
    }
}