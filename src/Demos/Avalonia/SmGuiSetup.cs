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
    
    /// Creates an SmGui App entry point for the given backend and remote sessions.
    public static SmGuiApp CreateGuiApp(SmGuiBackend backend) {
        return new BasicGuiApp(backend).WithSessions(Config);
    }
    
    /// Optionally, configures remote GUI support by starting an HTTP server with WebSocket hosting
    /// and connecting a WebRTC signaling client to a signaling server.
    public static void StartRemoteServices()
    {
        // WebSocket browser sessions: this app hosts the page.  nuget: Friflo.SmGui.Http
        var webApp = HttpUtils.CreateWebApplication(new IPEndPoint(IPAddress.IPv6Any, 8080));
        webApp.UseWebSocketGuiSessions(Config, new Uri("https://localhost:8080"));
        HttpUtils.Start(webApp);
        
        // WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
        SmSignalingClient.Connect(Config, new Uri("https://localhost:8081/?app=test-app"), AppIdType.Auto);
    }
}
