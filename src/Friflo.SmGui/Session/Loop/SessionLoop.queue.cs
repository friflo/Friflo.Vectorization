// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable InlineTemporaryVariable
// ReSharper disable SuggestVarOrType_SimpleTypes
// ReSharper disable SwitchStatementMissingSomeEnumCasesNoDefault
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Session;


public sealed class LoopRunner
{
    public readonly SmSessionLoop loop;

    public LoopRunner(SmSessionLoop loop) {
        this.loop = loop;
    }
    
    public void Run()
    {
        try {
            loop.Run();
        }
        finally {
            loop.Shutdown();
        }
    }
    
    public void Shutdown() => loop.Shutdown();
}


public partial class SmSessionLoop
{
    internal void Run()
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);
        if (sessionThreadId != Environment.CurrentManagedThreadId) throw InvalidThreadException();

        var eventReady = eventQueue.eventReady = new AutoResetEvent(true); // process pending events queue not empty
        
        loopRunning = true;

        while (loopRunning)
        {
            // Blocks thread cleanly with 0% CPU usage when empty. Wakes up immediately when an event arrives
            eventReady.WaitOne();

            while (queue.TryDequeue(out LoopEvent evt)) {
                Interlocked.Decrement(ref eventQueue.queueCount);
                if (evt.sessionId.id != 0) {
                    ProcessSessionEvent(evt);
                } else {
                    ProcessAppEvent (evt);
                }
            }
        }
        eventQueue.eventReady = null;
        eventReady.Dispose();
    }
    
    private void ProcessSessionEvent (in LoopEvent evt)
    {
        if (!sessions.TryGetValue(evt.sessionId, out var session)) {
            evt.Payload.Return();
            return;
        }
        var client          = session.client;
        // accumulate queued inputs per client - late-rendering
        var isQueueEmpty    = client.DecrementPendingEvents();
        
        try {
            switch (evt.type)
            {
                case LoopEventType.WebsocketInput:
                    session.ProcessInput(evt.Payload.Span);
                    if (isQueueEmpty) {
                        var sendBuffer = session.ProcessUI(AssetResources);
                        if (!sendBuffer.IsEmpty) {
                            client.Send(sendBuffer);  // MUST not block. No backpressure
                        }
                    }
                    break;
    
                case LoopEventType.TerminalDisconnected:
                case LoopEventType.WebsocketDisconnected:
                    RemoveSession(evt.sessionId);
                    break;

                case LoopEventType.TerminalInput:
                    var payloadSpan = evt.Payload.Span;
                    session.ProcessInput(payloadSpan);
                    if (isQueueEmpty) {
                        var sendBuffer  = session.ProcessUI(AssetResources);
                        client.Send(sendBuffer);  // MUST not block. No backpressure
                    }
                    break;
                case LoopEventType.RenderView:
                    if (isQueueEmpty) {
                        var sendBuffer = session.ProcessUI(AssetResources);
                        client.Send(sendBuffer);  // MUST not block. No backpressure
                    }
                    break;
                case LoopEventType.PostMessage:
                    session.guiView!.OnMessage(evt.state, evt.Payload, evt.data);
                    break;
            }
        } catch (Exception e) {
            Debug.Fail(e.ToString());
        } finally {
            evt.Payload.Return();
        }
    }
    
    private void ProcessAppEvent (in LoopEvent evt)
    {
        try {
            switch (evt.type) {
                case LoopEventType.ExitLoop:
                    break;
                case LoopEventType.WebsocketConnected: {
                    var client = (SmClient)evt.state!;
                    CreateGuiSession(client, (ConnectType)evt.data);
                    break;
                }
                case LoopEventType.TerminalConnected: {
                    var client          = (SmClient)evt.state!;
                    var newSession      = CreateTuiSession(client, evt.Payload, out var initPayload);
                    var initialMessage  = newSession.StartSession();
                    
                    client.Send(new SmSendMessage(initialMessage));  // MUST not block. No backpressure
                    
                    newSession.ProcessInput(initPayload.Span);
                    var sendBuffer = newSession.ProcessUI(AssetResources);
                    
                    client.Send(sendBuffer);  // MUST not block. No backpressure
                    break;
                }
                case LoopEventType.SetAppDirty:
                    SetAppDirtySync();
                    break;
                case LoopEventType.AppTick:
                    TickSessions();
                    break;
                case LoopEventType.DispatchAsync:
                    var continuation = (Action)evt.state!;
                    continuation.Invoke();
                    break;
            }
        } catch (Exception e) {
            Debug.Fail(e.ToString());
        } finally {
            evt.Payload.Return();
        }
    }
    
    private void TickSessions()
    {
        var tickedSessions = appTimer.tickedSessions;
        var count = tickedSessions.Count;
        for (var n = 0; n < count; n++)
        {
            var sessionId = tickedSessions[n];
            if (!sessions.TryGetValue(sessionId, out var session)) {
                continue;
            }
            eventQueue.TryEnqueueEvent(session.client, sessionId, LoopEventType.RenderView, null, default, 0);
        }
    }
    
    /// <summary>
    /// Processes all currently pending events in the queue synchronously.<br/>
    /// Render all sessions with pending events and send rendered draw lists to session clients via stream / socket.
    /// </summary>
    public void IterateSessions()
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);
        if (sessionThreadId != Environment.CurrentManagedThreadId) throw InvalidThreadException();

        var localQueue = queue;
        
        while (localQueue.TryDequeue(out LoopEvent evt))
        {
            Interlocked.Decrement(ref eventQueue.queueCount);
            
            if (evt.sessionId.id != 0) {
                ProcessSessionEvent(evt);
            } else {
                ProcessAppEvent(evt);
            }
        }
    }
    
    [MethodImpl(MethodImplOptions.NoInlining)]
    private InvalidOperationException InvalidThreadException()
    {
        var msg = $"Expect call from thread the session loop was created. expect: {sessionThreadId}  was; {Environment.CurrentManagedThreadId}";
        return new InvalidOperationException(msg);
    }
}