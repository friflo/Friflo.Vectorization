// See https://aka.ms/new-console-template for more information

using System;
using System.Net;
using Friflo.SmGui;
using Friflo.SmGui.Http;
using Friflo.SmGui.WebRTC;
using TestConsole;

var config = new AppConfig();

// WebSocket browser sessions: this app hosts the page.  nuget: Friflo.SmGui.Http
var webApp = HttpUtils.CreateWebApplication(new IPEndPoint(IPAddress.IPv6Any, 8080));
webApp.UseWebSocketGuiSessions(config, new Uri("https://localhost:8080"));
HttpUtils.Start(webApp);

// WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
var client = SmSignalingClient.Connect(config, new Uri(SignalingServer.Url), AppIdType.Auto);

MonoGameRunner.Run("BasicGui",  cx => new Demos.BasicGui.BasicGuiApp(cx).     WithSessions(config));
MonoGameRunner.Run("BasicDraw", cx => new Demos.BasicDraw.BasicDrawApp(cx).   WithSessions(config));

WgpuRunner.Run  ("BasicGui",    cx => new Demos.BasicGui.BasicGuiApp(cx).     WithSessions(config));
WgpuRunner.Run  ("BasicDraw",   cx => new Demos.BasicDraw.BasicDrawApp(cx).   WithSessions(config));

KniRunner.Run   ("BasicGui",    cx => new Demos.BasicGui.BasicGuiApp(cx).     WithSessions(config));
KniRunner.Run   ("BasicDraw",   cx => new Demos.BasicDraw.BasicDrawApp(cx).   WithSessions(config));

RaylibRunner.Run("BasicGui",    cx => new Demos.BasicGui.BasicGuiApp(cx).     WithSessions(config));
RaylibRunner.Run("BasicDraw",   cx => new Demos.BasicDraw.BasicDrawApp(cx).   WithSessions(config));

OpenTkRunner.Run("BasicGui",    cx => new Demos.BasicGui.BasicGuiApp(cx).     WithSessions(config));
OpenTkRunner.Run("BasicDraw",   cx => new Demos.BasicDraw.BasicDrawApp(cx).   WithSessions(config));

Sdl3Runner.Run  ("BasicGui",    cx => new Demos.BasicGui.BasicGuiApp(cx).     WithSessions(config));
Sdl3Runner.Run  ("BasicDraw",   cx => new Demos.BasicDraw.BasicDrawApp(cx).   WithSessions(config));

HttpUtils.Stop(webApp);
client.Close();

AppRunner.Run("Particles",      1280, 1200, wgpu => new Shaders.Particles.Renderer(wgpu));
AppRunner.Run("RenderTest",     1280, 1200, wgpu => new Shaders.RenderTest.Renderer(wgpu));
AppRunner.Run("ShadowMapping",  1280, 1200, wgpu => new Shaders.ShadowMapping.Renderer(wgpu));
AppRunner.Run("InstancedCube",  1280, 1200, wgpu => new Shaders.InstancedCube.Renderer(wgpu));
AppRunner.Run("TwoCubes",       1280, 1200, wgpu => new Shaders.TwoCubes.Renderer(wgpu));
AppRunner.Run("TexturedCube",   1280, 1200, wgpu => new Shaders.TexturedCube.Renderer(wgpu));
AppRunner.Run("ConfigTest",     1280, 1200, wgpu => new Shaders.RenderTest.ConfigTest(wgpu));

