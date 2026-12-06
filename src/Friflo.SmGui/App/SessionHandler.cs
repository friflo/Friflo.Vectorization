// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using Friflo.SmGui.Session;

// ReSharper disable ConvertToAutoPropertyWithPrivateSetter
// ReSharper disable CheckNamespace
namespace Friflo.SmGui;


public class SessionHandler
{
    public              SmSessionLoop?                          SessionLoop => sessionLoop;
    private             SmSessionLoop?                          sessionLoop;
    internal  readonly  ConcurrentDictionary<SmClient, bool>    clients     = [];
 
    protected SessionHandler(SmSessionLoop? sessionLoop) {
        this.sessionLoop = sessionLoop;
    }
    
    /// <summary>
    /// Adds the <see cref="SmGuiApp.SessionLoop"/> to the session handler after the <see cref="SmGuiApp"/> is created.<br/>
    /// To remove a <see cref="SmSessionLoop"/> call <see cref="RemoveSessionLoop"/>
    /// </summary>
    internal void AddSessionLoop(SmSessionLoop loop)
    {
        sessionLoop = loop;
        loop.SessionsChanged += OnSessionsChanged;
        foreach (var client in clients.Keys) {
            client.NewSession(loop);
            client.TryEnqueueAppEvent(LoopEventType.WebsocketConnected, client, default, (int)ConnectType.ReuseClient);
        }
    }

    /// <summary>
    /// Removes the <see cref="SmSessionLoop"/> added with <see cref="AddSessionLoop"/>
    /// </summary>
    internal void RemoveSessionLoop()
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
