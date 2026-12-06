// See https://aka.ms/new-console-template for more information

using System;
using System.Net;
using Friflo.SmGui;
using Friflo.SmGui.Http;
using Friflo.SmGui.WebRTC;
using CLI;

var config = new AppConfig();

// WebSocket browser sessions: this app hosts the page.  nuget: Friflo.SmGui.Http
var webApp = HttpUtils.CreateWebApplication(new IPEndPoint(IPAddress.IPv6Any, 8080));
webApp.UseWebSocketGuiSessions(config, new Uri("https://localhost:8080"));
HttpUtils.Start(webApp);

// WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
var client = SmSignalingClient.Connect(config, new Uri(SignalingServer.Url), AppIdType.Auto);

CliRunner.Run("Hello World",backend => new Demos.HelloWorld.HelloGuiApp(backend).WithSessions(config));
CliRunner.Run("BasicGui",   backend => new Demos.BasicGui.BasicGuiApp(backend).  WithSessions(config));
CliRunner.Run("BasicDraw",  backend => new Demos.BasicDraw.BasicDrawApp(backend).WithSessions(config));

HttpUtils.Stop(webApp);
client.Close();


public static class CliRunner
{
    public static int Run(string title, CreateGuiApp createGuiApp)
    {
        var cli = new Cli(title, createGuiApp);
        cli.Run();
        cli.Dispose();
        return 0;
    }
}