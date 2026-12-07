// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;


// ReSharper disable ConvertToAutoPropertyWithPrivateSetter
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Session;


public class ClientRegistry
{
    protected           SmSessionLoop?                          SessionLoop => sessionLoop;
    private             SmSessionLoop?                          sessionLoop;
    internal  readonly  ConcurrentDictionary<SmClient, bool>    clients     = [];
 
    protected ClientRegistry(SmSessionLoop? sessionLoop) {
        this.sessionLoop = sessionLoop;
    }
    
    protected void AddToConfig(AppConfig config) {
        config.Add(this);
    }
    
    internal void AttachSessionLoop(SmSessionLoop loop)
    {
        sessionLoop = loop;
        loop.SessionsChanged += OnSessionsChanged;
        foreach (var client in clients.Keys) {
            client.NewSession(loop);
            client.TryEnqueueAppEvent(LoopEventType.WebsocketConnected, client, default, (int)ConnectType.ReuseClient);
        }
    }

    internal void DetachSessionLoop()
    {
        sessionLoop?.SessionsChanged -= OnSessionsChanged;
        sessionLoop = null;
        foreach (var client in clients.Keys) {
            client.TryEnqueueSessionEvent(LoopEventType.WebsocketDisconnected, default);
        }
    }
    
    protected void CloseSessions()
    {
        sessionLoop = null;
        foreach (var client in clients.Keys) {
            client.Dispose();
        }
        clients.Clear();
    }
    
    protected virtual void OnSessionsChanged(SessionsChangedArgs args) { }
}

internal enum ConnectType
{
    NewClient   = 0,
    ReuseClient = 1
} 
