using System.Net;
using Demos.BasicGui;
using Friflo.SmGui;
using Friflo.SmGui.Http;
using Friflo.SmGui.WebRTC;

namespace WinFormsApp;

static class Program
{
    private static readonly AppConfig Config = new AppConfig();
    
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // WebSocket browser sessions: this app hosts the page.  nuget: Friflo.SmGui.Http
        var webApp = HttpUtils.CreateWebApplication(new IPEndPoint(IPAddress.IPv6Any, 8080));
        webApp.UseWebSocketGuiSessions(Config, new Uri("https://localhost:8080"));
        webApp.StartAsync();

        // WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
        SmSignalingClient.Connect(Config, new Uri("https://localhost:8081/?app=test-app"), AppIdType.Auto);
        
        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();
        Application.Run(new Form1());
    }
    
    
    /// <summary>
    /// Creates a <see cref="SmGuiApp"/> entry point for the given <paramref name="backend"/> in <see cref="Form1()"/>.
    /// </summary>
    public static SmGuiApp CreateGuiApp(SmGuiBackend backend)
    {
        var app = new BasicGuiApp(backend);
        app.SessionLoop?.AttachSessionHandlers(Config);
        return app;
    }
}