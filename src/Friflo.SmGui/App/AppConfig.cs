// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using Friflo.SmGui.Session;

// ReSharper disable InconsistentNaming
// ReSharper disable ConvertIfStatementToConditionalTernaryExpression
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui;


public interface IAppConfig
{
    public  string?     AppId       { get; }
    public  SmWebApp    WebApp      { get; }
    public  SmWebApp    WebRtcApp   { get; }
}


public struct SmWebApp
{
    public  string  Url     { get; private set; }
    public  bool    Enabled;

    public override string ToString() => Url;

    internal SmWebApp(string url) {
        Url     = url;
        Enabled = true;
    }
}


/// <summary>
/// <see cref="AppConfig"/> provides the configuration for browser clients using an HTTP server or a signaling client.
/// </summary>
/// <remarks>
/// <example>E.g. at startup in <c>Program.cs</c>
/// <code>
///     var config = new AppConfig();
///     
///     // WebSocket browser sessions: this app hosts the page.  nuget: Friflo.SmGui.Http
///     var webApp = HttpUtils.CreateWebApplication(new IPEndPoint(IPAddress.IPv6Any, 8080));
///     webApp.UseWebSocketGuiSessions(config, new Uri("https://localhost:8080"));
///     HttpUtils.Start(webApp);
///     
///     // WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
///     SmSignalingClient.Connect(config, new Uri("https://smgui.runasp.net/?app=demo-app"), AppIdType.Auto);
/// </code>
/// </example>
/// </remarks>
// Note: not a sealed class. Maybe useful to be extended by user
public class AppConfig : IAppConfig
{
    public  string?     AppId       { get; private set; }
    public  SmWebApp    WebApp      { get; private set; }
    public  SmWebApp    WebRtcApp   { get; private set; }

#region private fields
    internal readonly   List<ClientRegistry>    list = [];
    public   readonly   SmSessionLoop?          sessionLoop;
#endregion

    public  override    string                  ToString() => $"session handlers: {list.Count}";
    
    public AppConfig(SmSessionLoop? sessionLoop = null) {
        this.sessionLoop = sessionLoop;
        sessionLoop?.config = this;
        WebApp      = new SmWebApp("error: HTTP server not configured.\r\nCheck example at: https://github.com/friflo/Friflo.Vectorization/blob/main/src/Demos/MonoGame/Program.cs");
        WebRtcApp   = new SmWebApp("error: Signaling client not configured.\r\nCheck example at: https://github.com/friflo/Friflo.Vectorization/blob/main/src/Demos/MonoGame/Program.cs");
    }
    
    public void SetWebAppUrl(Uri uri)
    {
        WebApp = new SmWebApp($"{uri.Scheme}://{uri.Host}:{uri.Port}");
    }
    
    public void SetWebRtcUrl(Uri uri, string? appId) {
        AppId           = appId;
        if (appId == null) {
            WebRtcApp = new SmWebApp(uri.ToString());
        } else {
            WebRtcApp = new SmWebApp($"{uri.Scheme}://{uri.Host}:{uri.Port}/?app={appId}");
        }
    }
    
    internal void Add(ClientRegistry clientRegistry)
    {
        if (sessionLoop != null) {
            return;
        }
        list.Add(clientRegistry);
    }
    
    internal void RemoveSessionLoop()
    {
        foreach (var handler in list) {
            handler.DetachSessionLoop();
        }
    }
}
