using Avalonia;
using System;
using System.Net;
using Demos.BasicGui;
using Friflo.SmGui;
using Friflo.SmGui.Http;
using Friflo.SmGui.WebRTC;

namespace AvaloniaApp;

class Program
{
    private static readonly AppConfig Config = new AppConfig();
    
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        // WebSocket browser sessions: this app hosts the page.  nuget: Friflo.SmGui.Http
        var webApp = HttpUtils.CreateWebApplication(new IPEndPoint(IPAddress.IPv6Any, 8080));
        webApp.UseWebSocketGuiSessions(Config, new Uri("https://localhost:8080"));
        webApp.StartAsync();

        // WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
        SmSignalingClient.Connect(Config, new Uri("https://localhost:8081/?app=test-app"), AppIdType.Auto);
        
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        Console.WriteLine("Main finished");
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
    
    /// <summary>
    /// Creates a <see cref="SmGuiApp"/> entry point for the given <paramref name="backend"/> in <see cref="MainWindow()"/>.
    /// </summary>
    public static SmGuiApp CreateGuiApp(SmGuiBackend backend)
    {
        var app = new BasicGuiApp(backend);
        app.SessionLoop?.AttachSessionHandlers(Config);
        return app;
    }
}