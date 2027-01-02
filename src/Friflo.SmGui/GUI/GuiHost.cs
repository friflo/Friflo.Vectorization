// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


using System;
using System.Collections.Generic;
using System.Numerics;
using Friflo.SmGui.Runtime;

// ReSharper disable EmptyConstructor
// ReSharper disable ConvertConstructorToMemberInitializers
// ReSharper disable InlineTemporaryVariable
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui;

/// <summary>
/// Provides read-only access to the state of a GUI.
/// <list type="bullet">
///   <item>
///     Mouse events caused by a user, such as position, buttons, and wheel via <see cref="input"/>.
///   </item>
///   <item>
///     Stores window positions and sizes made by a user by dragging or resizing a window.
///   </item>
///   <item>
///     Stores scroll positions made by a user by dragging scroll bars or via the mouse wheel.
///   </item>
/// </list>
/// </summary>
public class GuiHost
{
    public   readonly   GuiInput                        input;
    internal readonly   Dictionary<string, GuiWindow>   windows     = new();
    internal readonly   List<GuiWindow>                 windowOrder = [];
    private             GuiWindow?                      topWindow;
    internal            ClientAction                    clientAction;

    internal            GuiWindow?                      TopWindow   => topWindow;

    public   override   string                          ToString()  => $"windows: {windows.Count}";

    public GuiHost() {
        input           = new GuiInput();
        clientAction    = NoopClientAction.Instance;
    }
    
    internal void NewFrame()
    {
        foreach (var window in windowOrder) {
            window.NewFrame();
        }
        input.NewFrame();
    }

    internal void AddEvent(in SmEvent ev) => input.AddEvent(ev);
    
    internal void SetClientActions(ClientAction clientAction) {
        this.clientAction = clientAction ?? throw new ArgumentNullException(nameof(clientAction));
    }
    
    internal void Shutdown()
    {
        windows.Clear();
        windowOrder.Clear();
        topWindow = null;
    }
    
    internal void SetTopWindow(GuiWindow window)
    {
        if (topWindow == window) return;

        windowOrder.Remove(window);
        windowOrder.Add(window);
        topWindow = window;
    }
    
    internal GuiWindow? GetTopWindowAt(Vector2 screenPos)
    {
        var order = windowOrder;
        for (int i = order.Count - 1; i >= 0; i--)
        {
            var win = order[i];
            if (win.bounds.Contains(screenPos)) {
                return win; // first window from top is target
            }
        }
        return null;
    }

    internal bool IsTopWindowAt(Vector2 screenPos, GuiWindow targetWindow)
    {
        return GetTopWindowAt(screenPos) == targetWindow;
    }
}


/// <summary>
/// Used exclusively by the app shell to push keyboard and mouse events to a GUI for a local backend.
/// </summary>
/// <remarks> 
/// Intentionally not reachable from user code: only the shell may inject input events.<br/>
/// Remote sessions use <see cref="GuiHost"/> directly, their events arrive through the remote channel.
/// </remarks>
public sealed class LocalHost : GuiHost
{
    public          SmRuntime               Runtime             { get; init; } = new();
    public          SmRuntimeEventHandler?  RuntimeEventHandler { get; init; }
    public event    Action?                 LocalViewInvalidated;
    public          ClientAction            ClientAction        { get => clientAction; set => SetClientActions(value); }

    public LocalHost() { }

    public new void NewFrame()                                              => base.NewFrame();

    public new void AddEvent(in SmEvent ev)                                 => input.AddEvent(ev);
    public     void AddMousePositionState(float x, float y)                 => input.AddMousePositionState(x, y);
    public     void AddMouseButtonState  (SmMouseButton button, bool down)  => input.AddMouseButtonState(button, down);
    
    
    internal void InvalidateLocalView() {
        LocalViewInvalidated?.Invoke();
    }
    
    public void Shutdown(SmGuiApp? app, SmBatch? batch, SmGuiBackend? backend)
    {
        Shutdown();
        app?.Shutdown();
        batch?.Shutdown();
        backend?.Shutdown();
    }
}