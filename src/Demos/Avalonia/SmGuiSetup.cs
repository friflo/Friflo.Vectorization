using System;
using System.Net;
using Demos.BasicGui;
using Friflo.SmGui;
using Friflo.SmGui.Http;
using Friflo.SmGui.WebRTC;

namespace AvaloniaApp;

public static class SmGuiSetup
{
    private static readonly AppConfig Config = new();
    
    /// <summary>
    /// Creates a <see cref="SmGuiApp"/> entry point for the given <paramref name="backend"/>.
    /// </summary>
    public static SmGuiApp CreateGuiApp(SmGuiBackend backend)
    {
        var app = new BasicGuiApp(backend);
        app.SessionLoop?.AttachSessionHandlers(Config);
        return app;
    }
    
    /// <summary>
    /// Optionally, configures remote GUI support by starting an HTTP server with WebSocket hosting
    /// and connecting a WebRTC signaling client to a signaling server.
    /// </summary>
    public static void RemoteSetupAsync()
    {
        // WebSocket browser sessions: this app hosts the page.  nuget: Friflo.SmGui.Http
        var webApp = HttpUtils.CreateWebApplication(new IPEndPoint(IPAddress.IPv6Any, 8080));
        webApp.UseWebSocketGuiSessions(Config, new Uri("https://localhost:8080"));
        webApp.StartAsync();
        
        // WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
        SmSignalingClient.Connect(Config, new Uri("https://localhost:8081/?app=test-app"), AppIdType.Auto);
    }
}
