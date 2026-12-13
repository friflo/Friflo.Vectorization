// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Linq;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;


// ReSharper disable RedundantLambdaParameterType
// ReSharper disable ConvertClosureToMethodGroup
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Http;


public static class SmSignalingExtensions
{
    public static void UseSignaling(this IApplicationBuilder app, SmSignaling signaling)
    {
        app.UseWebSockets();
        
        var handler = new SignalSocketHandler(signaling);
        app.Use(handler.HandleSignalRequestAsync);
    }
}

internal sealed class SignalSocketHandler
{
    private readonly    SmSignaling signaling;

    internal SignalSocketHandler(SmSignaling signaling)
    {
        this.signaling = signaling;
    }
    
    private static WebSocketAcceptContext CreateWebSocketAcceptContext()
    {
        // Enable permessage-deflate compression for this connection
        return new WebSocketAcceptContext {
            DangerousEnableCompression  = true,
        }; 
    }
    
    private int connectionId;

    internal async Task HandleSignalRequestAsync(HttpContext context, Func<Task> next)
    {
        var path = context.Request.Path;
        
        if (context.WebSockets.IsWebSocketRequest && path.StartsWithSegments("/signaling"))
        {
            try
            {
                var acceptContext   = CreateWebSocketAcceptContext();
                using var webSocket = await context.WebSockets.AcceptWebSocketAsync(acceptContext);
                
                var id                  = Interlocked.Increment(ref connectionId);
                var remoteEndpoint      = GetRemoteEndpoint(context.Connection);
                var remoteHash          = ShortSha256Hex(remoteEndpoint, 16);
                var remoteIdEndpoint    = $"{id}|{remoteEndpoint}";
                var connection          = $"{id}|{remoteHash}";
                Console.WriteLine($"Web client:   {remoteIdEndpoint}  -  {connection}");
                var peer            = new SmSignalPeer(webSocket, connection, remoteIdEndpoint);
                var ct = context.RequestAborted;
                await HandlePeerSessionAsync(peer, signaling, ct);
            }
            catch (Exception)
            {
                // ReSharper disable once MethodHasAsyncOverload
                // Console.Error.WriteLine($"[-] WebSocket error: {ex.Message}");
            }
            return;
        }
        await next();
    }
    
    private static string GetRemoteEndpoint(ConnectionInfo info) {
        return $"[{info.RemoteIpAddress?.ToString()}]:{info.RemotePort}";
    }
    
    private static string ShortSha256Hex(string input, int hexLength)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash)[..hexLength];
    }
    
    private static async Task HandlePeerSessionAsync(SmSignalPeer peer, SmSignaling signaling, CancellationToken cancellationToken)
    {
        // Allocate a reusable buffer for incoming websocket frames
        var buffer = new byte[1024 * 4];

        try
        {
            while (peer.webSocket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                // Receive incoming data segment asynchronously
                var result = await peer.webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);

                // Handle graceful close request from client
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await peer.webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing by client request", cancellationToken);
                    break;
                }

                // Handle text messages (typically JSON payloads for WebRTC SDP/ICE signaling)
                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = buffer.AsMemory(0, result.Count);
                    await signaling.ProcessMessageAsync(peer, message);
                    
                    // Process the signaling message
                    // await signaling.ProcessMessageAsync(peer, message);
                }
            }
        }
        catch (WebSocketException)
        {
            // Handle abrupt disconnections or network drops gracefully without crashing the server
        }
        finally
        {
            var setDirty = signaling.clientsMap.TryRemove(peer.connection, out _);
            var app = signaling.appsMap.Values.FirstOrDefault(app => app.peer == peer);
            if (app != null) {
                Console.WriteLine($"App offline:  {peer.remoteEndpoint}  -  '{app.name}'");
                app.online  = false;
                setDirty    = true;
            }
            if (setDirty) {
                signaling.SetDirty();
            }
            // Ensure socket resources are cleaned up when the loop exits
            if (peer.webSocket.State is WebSocketState.Open or WebSocketState.Aborted) {
                peer.webSocket.Dispose();
            }
        }
    }
}