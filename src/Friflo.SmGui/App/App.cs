// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Friflo.SmGui.Session;

// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable UnassignedField.Global
// ReSharper disable InconsistentNaming
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui;

/// <summary>
/// Represents the base class for a SmGui application, managing its lifecycle and rendering configuration.<br/>
/// The use of <see cref="SmGuiApp"/> is optional. It establishes a minimal skeleton for graphics-backend agnostic applications.
/// </summary>
/// <remarks>
/// The class is designed to be lightweight and keeps the library thin and non-opinionated.<br/>
/// It provides a lean API so that applications based on <see cref="SmGuiApp"/> remain decoupled from the underlying graphics backend.<br/>
/// Note: This class is used in <c>Friflo.SmGui</c> only by <see cref="AppConfig"/>.
/// </remarks>
public abstract class SmGuiApp
{
    /// <summary>
    /// Sets a custom background clear color for the backend window. <br/>
    /// Falls back to the color set by the specific backend when <see langword="null"/>.
    /// </summary>
    public  Color32? ClearValue;

    /// <summary>
    /// The <see cref="SessionLoop"/> is added via <see cref="AppConfig"/> to an HTTP server or a signaling client.<br/>
    /// See <see cref="AppConfig"/> example how to set up an HTTP server or a signaling client.
    /// </summary>
    public  readonly SmSessionLoop  SessionLoop;

    /// <summary>
    /// Factory used to create the <see cref="GuiView"/> for each session.
    /// </summary>
    protected        ViewFactory    ViewFactory { get; init => SessionLoop.viewFactory = value; } = DefaultView.Create;
    
    protected SmGuiApp(GuiContext cx)
    {
        SessionLoop = new SmSessionLoop(cx.Backend, cx.localHost, cx.LoopOptions) {
            ViewFactory = ViewFactory
        };
    }
    
    internal void Shutdown()
    {
        SessionLoop.Shutdown();
        Dispose();
    }
    
    protected virtual void Dispose() { }
    
    public abstract void RenderApp(SmBatch batch, int width, int height);
    
    /// <summary>
    /// Enables remote session support (such as an HTTP server or signaling client)
    /// for the GUI application using session handlers configured in <paramref name="config"/>.
    /// </summary>
    /// <param name="config">Configuration providing the session handlers to attach.</param>
    public SmGuiApp WithSessions(AppConfig config)
    {
        var loop = SessionLoop;
        loop.config = config;
        foreach (var handler in config.list) {
            handler.AttachSessionLoop(loop);
        }
        return this;
    }
    
    protected ViewSession CreateLocalSession() {
        return SessionLoop.CreateLocalSession();
    }
}


/// <summary>
/// Factory delegate used to instantiate a <see cref="SmGuiApp"/> with a given backend.
/// </summary>
public delegate SmGuiApp CreateGuiApp(GuiContext cx);


/// <summary>
/// Initialization context passed to <see cref="CreateGuiApp"/> containing the graphics backend and a <see cref="LocalHost"/>.
/// </summary>
public readonly struct GuiContext
{
    public   readonly   SmGuiBackend    Backend;
    public              LoopOptions?    LoopOptions { get; init; }
    
    internal readonly   LocalHost       localHost;
    
    public GuiContext(SmGuiBackend backend, LocalHost localHost) {
        this.Backend    = backend;
        this.localHost  = localHost;
    }
}




