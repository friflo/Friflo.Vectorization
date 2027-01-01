// See https://aka.ms/new-console-template for more information

// ReSharper disable ConvertToLocalFunction
using System;
using System.Net;
using Friflo.SmGui;
using Friflo.SmGui.Http;
using Friflo.SmGui.SDL3GPU;
using Friflo.SmGui.WebRTC;
using SDL3;

var config = new AppConfig();

// WebSocket browser sessions: this app hosts the page.  nuget: Friflo.SmGui.Http
var webApp = HttpUtils.CreateWebApplication(new IPEndPoint(IPAddress.IPv6Any, 8080));
webApp.UseWebSocketGuiSessions(config, new Uri("https://localhost:8080"));
HttpUtils.Start(webApp);

// WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
var client = SmSignalingClient.Connect(config, new Uri(SignalingServer.Url), AppIdType.Auto);

Sdl3Runner.Run("Hello World",   backend => new Demos.HelloWorld.HelloGuiApp(backend).WithSessions(config));
Sdl3Runner.Run("BasicGui",      backend => new Demos.BasicGui.BasicGuiApp(backend).  WithSessions(config));
Sdl3Runner.Run("BasicDraw",     backend => new Demos.BasicDraw.BasicDrawApp(backend).WithSessions(config));

HttpUtils.Stop(webApp);
client.Close();


public static class Sdl3Runner
{
    public static void Run(string title, CreateGuiApp createGuiApp)
    {
        if (!SDL.Init(SDL.InitFlags.Video | SDL.InitFlags.Gamepad)) throw new Exception($"SDL3 initialization failed: {SDL.GetError()}");
        var window = new Sdl3GpuWindow($"{title} - SDL3 GPU", 1280, 1200, createGuiApp, new DefaultGuiAssets()); // , wgpuHost => new WgpuRenderer(wgpuHost));
        window.Run();
    }
}