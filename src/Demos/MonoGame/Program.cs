// See https://aka.ms/new-console-template for more information

using System;
using System.Net;
using Friflo.SmGui;
using Friflo.SmGui.Http;
using Friflo.SmGui.WebRTC;
using MonoGame;

var config = new AppConfig();

// WebSocket browser sessions: this app hosts the page.  nuget: Friflo.SmGui.Http
var webApp = HttpUtils.CreateWebApplication(new IPEndPoint(IPAddress.IPv6Any, 8080));
webApp.UseWebSocketGuiSessions(config, new Uri("https://localhost:8080"));
HttpUtils.Start(webApp);

// WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
var client = SmSignalingClient.Connect(config, new Uri(SignalingServer.Url), AppIdType.Auto);

MonoGameRunner.Run("Hello World",   backend => new Demos.HelloWorld.HelloGuiApp(backend).WithSessions(config));
MonoGameRunner.Run("BasicGui",      backend => new Demos.BasicGui.BasicGuiApp(backend).  WithSessions(config));
MonoGameRunner.Run("BasicDraw",     backend => new Demos.BasicDraw.BasicDrawApp(backend).WithSessions(config));

HttpUtils.Stop(webApp);
client.Close();


public static class MonoGameRunner
{
    public static void Run(string title, CreateGuiApp createGuiApp)
    {
        var window = new XnaWindow($"{title} - MonoGame", 1280, 1200, createGuiApp);
        window.Run();
        window.Dispose();
    }
}