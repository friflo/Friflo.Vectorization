// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Friflo.SmGui.Headless;
using Friflo.SmGui.TUI;
using Friflo.SmGui.TUI.Session;

// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable InlineTemporaryVariable
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable ConvertConstructorToMemberInitializers
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Session;


public enum SessionsChangedType
{
    Added,
    Removed,
}


public readonly struct SessionsChangedArgs
{
    public readonly SessionId           sessionId;
    public readonly SessionsChangedType type;

    public override string              ToString() => $"sessionId: {sessionId}  {type}";

    public SessionsChangedArgs(SessionId sessionId, SessionsChangedType type) {
        this.sessionId  = sessionId;
        this.type       = type;
    }
}


public sealed class LoopOptions
{
    public  bool    UseSecureSessionGuids { get; init; }
}

public delegate void SessionsChanged(SessionsChangedArgs args);


/// <summary>
/// Manages concurrent client sessions (such as web browsers, remote terminals, or consoles),
/// processing queued user inputs and coordinating on-demand frame rendering and transmission
/// exclusively for clients with pending input or dirty states.
/// </summary>
/// <remarks>
/// <b>Key Feature</b><br/>
/// All client sessions are processed exclusively on the main thread, enabling lock-free access
/// to application and session state and greatly simplifying application development.<br/>
/// <br/>
/// The <see cref="ViewFactory"/> delegate passed to the <see cref="SmSessionLoop"/> constructor must return an instance implementing <see cref="GuiView"/>.<br/>
/// If a client has pending input or a dirty session, a new frame is rendered via <see cref="GuiView.RenderView"/> and transmitted to the client.<br/>
/// <br/>
/// Use <see cref="Run"/> to let the loop run automatically (ideal for console and terminal applications).<br/>
/// Alternatively, call <see cref="IterateSessions"/> periodically if your application manages its own custom event loop, such as a game loop.
/// </remarks>
public sealed partial class SmSessionLoop : IDisposable
{
    public   readonly   AssetResources          resources;
    public              IAppConfig              Config              => config;
    public              int                     SessionCount        => sessions.Count;
    public   event      SessionsChanged?        SessionsChanged;
    public              AppTimer                AppTimer            => appTimer;
    public   event      Action?                 LocalViewInvalidated { add    => localClient?.LocalViewInvalidated += value;
                                                                       remove => localClient?.LocalViewInvalidated -= value; }    
    
    public   required   ViewFactory             ViewFactory         { get   => viewFactory ?? throw new ObjectDisposedException(nameof(ViewFactory));
                                                                      init  => viewFactory = value; }

    public   override   string                  ToString()          => $"sessions: {sessions.Count}";

#region private fields
    internal            ViewFactory?                                viewFactory         = DefaultView.Create;
    internal            AppConfig                                   config              = new(); // add default config without a session loop
    internal readonly   bool                                        useSecureSessionGuids;
    // --- queue
    internal readonly   SmEventQueue                                eventQueue;
    internal readonly   ConcurrentQueue<LoopEvent>                  queue               = new();
    //
    private  readonly   Dictionary<SessionId, SmSession>            sessions            = new(); // non-thread-safe state
    private  readonly   ConcurrentDictionary<SessionId, SmSession>  concurrentSessions  = new(); // thread-safe - used only for SetSessionDirty(SessionId) 
    internal readonly   int                                         sessionThreadId;
    private             bool                                        loopRunning;        // true when using SmSessionLoop.Run()
    private             bool                                        isDisposed;
    internal readonly   TuiSessionShared                            tuiShared;          // shared among all TuiSession's
    internal readonly   GuiSessionShared                            guiShared;          // shared among all GuiSession's
    internal readonly   CpuBackend                                  cpuBackend;         // shared among all sessions
    internal readonly   AppTimer                                    appTimer;           // shared among all sessions
    internal readonly   SmGuiBackend                                localBackend;
    private             ViewSession?                                localSession;
    private             LocalClient?                                localClient;
    private  readonly   LocalHost?                                  localHost;
#endregion
    
    public SmSessionLoop(SmGuiBackend localBackend, LocalHost? localHost = null, LoopOptions? options = null)
    {
        this.localBackend   = localBackend;
        if (localBackend is not CpuBackend cpu) {
            cpuBackend = new CpuBackend("CPU", localBackend);
        } else {
            cpuBackend     = cpu;  // TAG_CPU
        }
        resources           = new AssetResources(cpuBackend);
        eventQueue          = new SmEventQueue(this);
        
        tuiShared           = new TuiSessionShared();
        guiShared           = new GuiSessionShared();
        sessionThreadId     = Environment.CurrentManagedThreadId;
        appTimer            = new AppTimer(this, 60);
        
        useSecureSessionGuids   = options?.UseSecureSessionGuids ?? false;
        this.localHost = localHost;
        if (localHost == null) {
            return;
        }
        eventQueue.runtime = localHost.Runtime;
        var runtimeEventHandler = localHost.RuntimeEventHandler;
    
        eventQueue.runtimeEventHandler = runtimeEventHandler;
        if (runtimeEventHandler != null) {
            runtimeEventHandler.ProcessReadyEvents += IterateSessions;
        }
    }
    
    /// <summary>
    /// Note: Must be called from loop (main) thread.
    /// </summary>
    public void Dispose()
    {
        if (isDisposed) {
            return;
        }
        localSession = null;
        localClient  = null;
        viewFactory  = null;
        
        config.RemoveSessionLoop();
        isDisposed = true;
        appTimer.Dispose();
        
        var runtimeEventHandler = eventQueue.runtimeEventHandler;
        if (runtimeEventHandler != null) {
            runtimeEventHandler.ProcessReadyEvents -= IterateSessions;
        }
        loopRunning = false;
        eventQueue.ExitLoop();
        
        foreach (var session in sessions.Values) {
            session.client.ResetSession();
        }
        concurrentSessions.Clear();
        sessions.Clear();
    }
    
#region internal methods
    private TuiSession CreateTuiSession(SmClient client, Payload payload, out Memory<byte> firstPayload)
    {
        var firstLine       = payload.Span.IndexOf((byte)'\n');

        var sessionTimer    = new SessionTimer(appTimer, client.SessionId);
        var keys            = new SessionKeys(client.SessionId, default);
        var guiHost         = new GuiHost();
        var session         = new TuiSession(client, guiHost, keys, this, sessionTimer, TuiColorMode.RGB24);
        var viewSession     = new ViewSession(this, session, client, session.cpuBackend, sessionTimer);
        ViewFactory(viewSession);
        session.viewSession = viewSession;
        
        AddSession(client.SessionId, session);
        
        var msgStart    = firstLine == -1 ? 0 : firstLine + 1;
        firstPayload    = payload.GetMemory(msgStart);
        
        SessionsChanged?.Invoke(new SessionsChangedArgs(client.SessionId, SessionsChangedType.Added));
        return session;
    }

    private void CreateGuiSession(SmClient client, ConnectType connectType)
    {
        var sessionId       = client.SessionId;
        var sessionTimer    = new SessionTimer(appTimer, sessionId);
        var sessionGuid     = useSecureSessionGuids ? new SessionGuid(Guid.NewGuid()) : new SessionGuid(sessionId.id);
        var keys            = new SessionKeys(sessionId, sessionGuid);
        var host            = new GuiHost();
        var session         = new GuiSession(client, host, keys, this, sessionTimer);
        var viewSession     = new ViewSession(this, session, client, session.guiBackend, sessionTimer);
        ViewFactory(viewSession);
        session.viewSession = viewSession;
        
        AddSession(client.SessionId, session);
        
        if (connectType == ConnectType.ReuseClient) {
            client.SendCommand(new SmSendCommand("init-gui"));
        }
        SessionsChanged?.Invoke(new SessionsChangedArgs(client.SessionId, SessionsChangedType.Added));
    }
    
    internal ViewSession CreateLocalSession()
    {
        if (localSession != null) {
            return localSession;
        }
        if (localHost == null) {
            throw new InvalidOperationException("GuiContext / SmSessionLoop was created with localHost == null");
        }
        var client          = new LocalClient(this);
        var sessionId       = client.SessionId;
        var sessionTimer    = new SessionTimer(appTimer, sessionId);
        var sessionGuid     = useSecureSessionGuids ? new SessionGuid(Guid.NewGuid()) : new SessionGuid(sessionId.id);
        var keys            = new SessionKeys(sessionId, sessionGuid);
        var session         = new LocalSession(client, localHost, keys);
        var viewSession     = new ViewSession(this, session, client, localBackend, sessionTimer);
        session.viewSession = viewSession;
        localClient         = client;
        localSession        = viewSession;
        
        AddSession(client.SessionId, session);
       
        SessionsChanged?.Invoke(new SessionsChangedArgs(client.SessionId, SessionsChangedType.Added));
        return viewSession;
    }

    /// Is called only from session loop thread. Synchronizing Add/Remove is not necessary for set dirty.
    private void AddSession(SessionId sessionId, SmSession session)
    {
        sessions          [sessionId] = session;
        concurrentSessions[sessionId] = session;
    }
    
    /// Is called only from session loop thread. Synchronizing Add/Remove is not necessary for set dirty.
    private void RemoveSession(SessionId sessionId)
    {
        appTimer.AddRemoveSession(sessionId, false);
        concurrentSessions.TryRemove(sessionId, out _);
        if (!sessions.Remove(sessionId, out var session)) {
            return;
        }
        session.client.eventQueue = null;
        var batch = session.Batch;
        batch.Reset();
        resources.RemoveSessionResources(session.keys.guid);
        session.viewSession?.Reset();
        session.viewSession = null;
        
        SessionsChanged?.Invoke(new SessionsChangedArgs(sessionId, SessionsChangedType.Removed));
    }
    
    private void SetAppDirtySync()
    {
        foreach (var session in sessions.Values) {
            if (session.SetDirty()) {
                continue;
            }
            session.client.TryEnqueueSessionEvent(LoopEventType.RenderView, default);
        }
    }
#endregion

    /// <summary>
    /// Enqueues a redraw (<see cref="GuiView.RenderView"/>) for all clients of the app.
    /// </summary>
    /// <remarks>
    /// Applies to native GUI window, console TUI, browser clients, and terminal emulators.<br/>
    /// The method is threadsafe and can be called from any thread.
    /// </remarks>
    public void SetAppDirty()
    {
        if (sessionThreadId == Environment.CurrentManagedThreadId) {
            SetAppDirtySync();
            return;
        }
        eventQueue.TryEnqueueEvent(null, default, LoopEventType.SetAppDirty, null, default, 0);
    }
    
    /// <summary>
    /// Enqueues a redraw (<see cref="GuiView.RenderView"/>) for all clients of a specific session.
    /// </summary>
    /// <remarks>
    /// Applies to native GUI window, console TUI, browser clients, and terminal emulators.<br/>
    /// The method is threadsafe and can be called from any thread.
    /// </remarks>
    public void SetSessionDirty(SessionId sessionId)
    {
        if (!concurrentSessions.TryGetValue(sessionId, out var session)) {
            return;
        }
        if (session.SetDirty()) {
            return;
        }
        session.client.TryEnqueueSessionEvent(LoopEventType.RenderView, default);
    }
    
    /// <summary>
    /// Dispatches the current asynchronous continuation to be executed on the session loop thread.<br/>
    /// After processing use <see cref="ThreadPoolAwaiter.SwitchToAsync"/> to switch execution
    /// to worker thread before entering a blocking state. 
    /// </summary>
    /// <remarks>
    /// <para><b>Use Case:</b> Used within async endpoints or background handlers to safely access or mutate 
    /// shared session state without relying on traditional locks (<c>lock</c> statements).</para>
    /// <para><b>Intent:</b> Enforces <i>Thread Confinement</i> by ensuring that all state interactions happen 
    /// sequentially on a single dedicated loop thread, completely eliminating lock contention, race conditions, 
    /// and potential deadlocks under high concurrency.</para>
    /// </remarks>
    /// <returns>A lightweight <see cref="LoopAwaiter"/> that transitions the execution context to the loop.</returns>
    public LoopAwaiter DispatchAsync()
    {
        return new LoopAwaiter(this);
    }
}

