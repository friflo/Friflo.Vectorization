using Demos.BasicGui;
using Friflo.SmGui;
using Friflo.SmGui.WebRTC;

namespace UnoApp;

public static class SmGuiSetup
{
    private static readonly AppConfig Config = new();
    
    /// Creates an SmGui App entry point for the given backend and remote sessions.
    public static SmGuiApp CreateGuiApp(SmGuiBackend backend) {
        return AppFactory.CreateApp(backend).WithSessions(Config);
    }
    
    /// Optionally, configures remote GUI support by starting an HTTP server with WebSocket hosting
    /// and connecting a WebRTC signaling client to a signaling server.
    public static void StartRemoteServices()
    {
        // Adding package 'Friflo.SmGui.Http' led to an error in the csproj: no runtime pack for Microsoft.AspNetCore.App.
        // Friflo.SmGui.Http uses <FrameworkReference Include="Microsoft.AspNetCore.App" />.
        // Desktop & Android will build successfully. To simplify the csproj and keep a unified setup, the HTTP server is omitted.
        
        // WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
        SmSignalingClient.Connect(Config, new Uri(SignalingServer.Url), AppIdType.Auto);
    }
}
