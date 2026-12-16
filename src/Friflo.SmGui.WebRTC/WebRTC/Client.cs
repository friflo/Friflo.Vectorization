// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.IO;
using System.Net.WebSockets;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Friflo.SmGui.Session;

// ReSharper disable EmptyGeneralCatchClause
// ReSharper disable RedundantExtendsListEntry
// ReSharper disable SuggestVarOrType_BuiltInTypes
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WebRTC;

public enum AppIdType
{
    /// <summary>
    /// The signaling server assigns a dynamic app id by appending a sequence number to the passed app id (e.g., <c>demo-app.4</c>).<br/>
    /// This allows multiple instances of the same application to register on the signaling server.<br/>
    /// The final app id is available at <see cref="AppConfig.AppId"/>.
    /// </summary>
    Auto,
    
    /// <summary>
    /// The app id is fixed. Only a single client can be registered with a unique app id.<br/>
    /// If an app is already registered with the same app id an exception is thrown.
    /// </summary>
    Fixed
}

public sealed partial class SmSignalingClient : ClientRegistry
{
    private     ClientWebSocket?    clientWebSocket;
    internal    SmSessionLoop?      GetSessionLoop() => SessionLoop;

        
    private SmSignalingClient(SmSessionLoop? loop) : base(loop)
    {
        loop?.SessionsChanged += SendSessionsChanged;
    }
    
    protected override void OnSessionsChanged(SessionsChangedArgs args) {
        SendSessionsChanged(args);
    }
    
    private void SendSessionsChanged(SessionsChangedArgs args)
    {
        var loop = SessionLoop;
        if (loop == null || clientWebSocket == null) {
            return;
        }
        var msg     = new SignalMessage{ type = "stats", app = loop.Config.AppId, sessions = loop.SessionCount };
        var payload = JsonSerializer.SerializeToUtf8Bytes(msg, ApiJson.Default.SignalMessage);
        _ =  clientWebSocket.SendAsync(payload, WebSocketMessageType.Text, true, CancellationToken.None);
    }
    
    private static string? GetQueryValue(Uri uri, string key)
    {
        if (string.IsNullOrEmpty(uri.Query))
            return null;

        // Trim leading '?' and split parameters
        foreach (var pair in uri.Query[1..].Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = pair.IndexOf('=');
            var rawKey = idx >= 0 ? pair[..idx] : pair;
            var currentKey = Uri.UnescapeDataString(rawKey.Replace('+', ' '));

            if (!string.Equals(currentKey, key, StringComparison.Ordinal))
                continue;

            if (idx < 0) {
                return string.Empty;
            }
            var rawValue = pair[(idx + 1)..];
            return Uri.UnescapeDataString(rawValue.Replace('+', ' '));
        }
        return null;
    }
    
    // ReSharper disable once MemberCanBePrivate.Global
    public static Uri GetSignalingWebSocketUri(Uri uri) {
         return new Uri($"{(uri.Scheme == "https" ? "wss" : "ws")}://{uri.Host}:{uri.Port}/signaling");
    }
    
    /// <summary>
    /// Connects a WebRTC signaling client, blocks until connected, and registers the session handler in <paramref name="config"/>.
    /// </summary>
    public static SmSignalingClient Connect(AppConfig config, Uri uri, AppIdType appIdType, CancellationToken cancellationToken = default)
    {
        if (OperatingSystem.IsBrowser()) throw new PlatformNotSupportedException($"Browser requires: {nameof(ConnectAsync)}");
        var app = GetQueryValue(uri, "app")!;
        config.SetWebRtcUrl(uri, app);
        var wsUri = GetSignalingWebSocketUri(uri);
        var signalingClient = new SmSignalingClient(config.sessionLoop);
        var finalAppId = signalingClient.ConnectAsync(wsUri, app, appIdType, cancellationToken).GetAwaiter().GetResult(); // stay on main thread
        
        signalingClient.AddToConfig(config);
        config.SetWebRtcUrl(uri, finalAppId);
        
        _ = signalingClient.RunAsync();
        return signalingClient;
    }
    
    public static async Task<SmSignalingClient> ConnectAsync(AppConfig config, Uri uri, AppIdType appIdType, CancellationToken cancellationToken = default)
    {
        var app = GetQueryValue(uri, "app")!;
        config.SetWebRtcUrl(uri, app);
        var signalingClient =  new SmSignalingClient(config.sessionLoop);
        var wsUri = GetSignalingWebSocketUri(uri);
        var finalAppId = await signalingClient.ConnectAsync(wsUri, app, appIdType, cancellationToken);
        
        signalingClient.AddToConfig(config);
        config.SetWebRtcUrl(uri, finalAppId);
        
        _ = signalingClient.RunAsync();
    
        return signalingClient;
    }
    
    /// <summary>
    /// Closes the signaling WebSocket and blocks until closing and session cleanup complete.
    /// </summary>
    /// <remarks>
    /// Close runs on a thread-pool thread to avoid SynchronizationContext deadlocks.<br/>
    /// This is required on frameworks like WPF, MAUI, WinUI, Uno, Avalonia, ... because their
    /// UI SynchronizationContext/Dispatcher can deadlock or throw re-entrancy errors when blocking synchronously.
    /// </remarks>
    public void Close()
    {
        var webSocket = clientWebSocket;
        if (webSocket == null) {
            return;
        }
        clientWebSocket = null;
        // Fire-and-forget close handshake so the caller thread never blocks.
        Task.Run(async () => {
            try {
                using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
                await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "", cts.Token).ConfigureAwait(false);
            } catch {
                webSocket.Abort();
            } finally {
                webSocket.Dispose();
            }
        }).GetAwaiter().GetResult();
        
        // close session after signaling socket. They are not that important
        CloseSessions();
    }
    
    // .ConfigureAwait(false)  required to prevent blocking Connect()
    public async Task<string?> ConnectAsync(Uri uri, string app, AppIdType appIdType, CancellationToken cancellationToken = default)
    {
        clientWebSocket = new ClientWebSocket();

        // Connect to the specified signaling server URL
        await clientWebSocket.ConnectAsync(uri, cancellationToken).ConfigureAwait(false);
        
        int sessionCount = SessionLoop?.SessionCount ?? 0;
        var idType      = appIdType == AppIdType.Auto ? "auto" : null;
        var msg         = new SignalMessage{ type = "register", app = app, sdpOrCandidate = idType, sessions = sessionCount };
        byte[] payload  = JsonSerializer.SerializeToUtf8Bytes(msg, ApiJson.Default.SignalMessage);

        await clientWebSocket.SendAsync(payload, WebSocketMessageType.Text, true, cancellationToken).ConfigureAwait(false);
        
        var result = await ReadChunksAsync(clientWebSocket, cancellationToken).ConfigureAwait(false);
        
        if (result.MessageType != WebSocketMessageType.Text) {
            throw new InvalidOperationException($"expect Text message. was {result.MessageType}");
        }
        var messageBuffer = memoryStream.GetBuffer().AsMemory(0, (int)memoryStream.Length);
        if (!SignalMessage.TryParse(messageBuffer.Span, out var message)) {
            throw new InvalidOperationException($"invalid message response");
        }
        if (message.sdpOrCandidate != "registered") {
            throw new InvalidOperationException($"register failed: {message.sdpOrCandidate}");
        }
        return message.app;
    }
    
    public Task RunAsync()
    {
        if (clientWebSocket == null) throw new InvalidOperationException("ClientWebSocket not initialized");
        // Dedicated background thread execution equivalent to TaskCreationOptions.LongRunning
        var serverTask = Task.Factory.StartNew(
            () => RunLoopAsync(),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default
        ).Unwrap();
        return serverTask;
    }
        
    private async Task RunLoopAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await RunWebSocketReceiveLoopAsync(clientWebSocket!, cancellationToken);
        }
        catch (WebSocketException)
        {
            // Handle unexpected drops or client disconnects gracefully
        }
    }
    
    private readonly    MemoryStream    memoryStream = new();
    private readonly    byte[]          buffer = new byte[1024 * 4];
    
    private async Task RunWebSocketReceiveLoopAsync(WebSocket webSocket, CancellationToken cancellationToken)
    {
        while (webSocket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
        {
            var result = await ReadChunksAsync(webSocket, cancellationToken);

            // Process the complete message payload based on its type
            if (result.MessageType == WebSocketMessageType.Text)
            {
                var messageBuffer = memoryStream.GetBuffer().AsMemory(0, (int)memoryStream.Length);
                
                // Handle incoming signaling message (e.g., SDP offer/answer or ICE candidate)
                await ProcessSignalingMessage(webSocket, messageBuffer);
            }
            else if (result.MessageType == WebSocketMessageType.Binary)
            {
                // Handle binary payloads if needed
                // byte[] binaryData = memoryStream.ToArray();
            }
        }
    }
    
    // .ConfigureAwait(false)  required to prevent blocking Connect()
    private async Task<WebSocketReceiveResult> ReadChunksAsync(WebSocket webSocket, CancellationToken cancellationToken)
    {
        memoryStream.SetLength(0); // Reset stream for each new message

        WebSocketReceiveResult result;
        // Read chunks until the complete message is received (handles fragmentation)
        do
        {
            result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken).ConfigureAwait(false);

            if (result.MessageType == WebSocketMessageType.Close)
            {
                if (webSocket.State is WebSocketState.Open) {
                    try {
                        var msg = "Closing by remote peer request";
                        await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, msg, CancellationToken.None).ConfigureAwait(false);
                    } catch {
                        // ignore exception in close. Nothing usefully to do now.
                    }
                }
                return result;
            }
            memoryStream.Write(buffer, 0, result.Count);
        } 
        while (!result.EndOfMessage);
        
        return result;
    }
}