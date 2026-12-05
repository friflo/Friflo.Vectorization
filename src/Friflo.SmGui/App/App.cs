// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Friflo.SmGui.Session;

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
public abstract class SmGuiApp : IDisposable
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
    
    protected        ViewFactory    ViewFactory         { get; init => SessionLoop.viewFactory = value; } = CreateDefaultRemoteView;
    
    protected SmGuiApp(SmGuiBackend backend, LoopOptions? options = null)
    {
        SessionLoop = new SmSessionLoop(backend, options) {
            ViewFactory = ViewFactory
        };
    }

    public abstract void RenderApp(SmBatch batch, int width, int height);
    public virtual  void Dispose() { }
    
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
            handler.AddSessionLoop(loop);
        }
        return this;
    }
    
    private static GuiView CreateDefaultRemoteView(ViewSession session) {
        return new DefaultRemoteGuiView(session);
    }
}

/// <summary>
/// Factory delegate used to instantiate a <see cref="SmGuiApp"/> with a given backend.
/// </summary>
public delegate SmGuiApp CreateGuiApp(SmGuiBackend backend);


public sealed class DefaultRemoteGuiView : GuiView
{
    public DefaultRemoteGuiView(ViewSession session) : base(session)
    { }

    public override void RenderView(SmBatch batch, int width, int height) {
        var gui = batch.BeginGui(width, height);
        
        using (gui.BeginWindow("Info", new(100, 60), new(700, 500))) {
            gui.Label("Default remote GuiView");
            gui.Label("");
            gui.Label("Extend GuiView for a custom view");
            if (gui.Button("See Example")) {
                // TODO  use simple Hello View example
                gui.Action.OpenUrl("https://github.com/friflo/Friflo.Vectorization/blob/main/src/Demos/Apps/BasicGui/View.cs");    
            }
            gui.Label("");
            gui.Label("Try remote latency by dragging");
            gui.Label("Check: DevTools > Network > ws");
        }
    }
}

