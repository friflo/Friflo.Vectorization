// See https://aka.ms/new-console-template for more information

// ReSharper disable ConvertToLocalFunction
using System;
using System.Net;
using Friflo.SmGui;
using Friflo.SmGui.Http;
using Friflo.SmGui.WebRTC;
using Friflo.WGPU;
using Friflo.WGPU.SDL3;
using SDL3;

var config = new AppConfig();

// WebSocket browser sessions: this app hosts the page.  nuget: Friflo.SmGui.Http
var webApp = HttpUtils.CreateWebApplication(new IPEndPoint(IPAddress.IPv6Any, 8080));
webApp.UseWebSocketGuiSessions(config, new Uri("https://localhost:8080"));
await webApp.StartAsync();

// WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
SmSignalingClient.Connect(config, new Uri("https://localhost:8081/?app=test-app"), AppIdType.Auto);

WgpuRunner.Run("BasicGui",   backend => new Demos.BasicGui.BasicGuiApp(backend).  WithSessions(config));
WgpuRunner.Run("BasicDraw",  backend => new Demos.BasicDraw.BasicDrawApp(backend).WithSessions(config));

await webApp.StopAsync();


public static class WgpuRunner
{
    public static int Run(string title, CreateGuiApp createGuiApp)
    {
        if (!SDL.Init(SDL.InitFlags.Video | SDL.InitFlags.Gamepad)) throw new Exception($"SDL3 initialization failed: {SDL.GetError()}");
        var window = new Sdl3Window();
        CreateRenderer createRenderer = wgpuHost => new WgpuRenderer(wgpuHost);
        var opt = new InitOptions{ title = $"{title} - wgpu", width = 1280, height = 1200, createRenderer = createRenderer, createGuiApp = createGuiApp };
        return window.EnterAppMain(opt);
    }
}