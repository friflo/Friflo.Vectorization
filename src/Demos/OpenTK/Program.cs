// See https://aka.ms/new-console-template for more information

using System.Net;
using Friflo.SmGui;
using Friflo.SmGui.Http;
using Friflo.SmGui.WebRTC;
using OpenTK;

var config = new AppConfig();

// WebSocket browser sessions: this app hosts the page.  nuget: Friflo.SmGui.Http
var webApp = HttpUtils.CreateWebApplication(new IPEndPoint(IPAddress.IPv6Any, 8080));
webApp.UseWebSocketGuiSessions(config, new Uri("https://localhost:8080"));
await webApp.StartAsync();

// WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
SmSignalingClient.Connect(config, new Uri("https://localhost:8081/?app=test-app"), AppIdType.Auto);

OpenTkRunner.Run("BasicGui",    backend => new Demos.BasicGui.BasicGuiApp(backend).  WithSessions(config));
OpenTkRunner.Run("BasicDraw",   backend => new Demos.BasicDraw.BasicDrawApp(backend).WithSessions(config));

await webApp.StopAsync();


public static class OpenTkRunner
{
    public static int Run(string title, CreateGuiApp createGuiApp)
    {
        var window = OpenTkWindow.Create($"{title} - OpenTK", 1280, 1200, createGuiApp);
        window.Run();
        window.Dispose();
        return 0;
    }
}

