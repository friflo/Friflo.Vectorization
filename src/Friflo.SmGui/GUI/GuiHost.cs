// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


using System;
using System.Collections.Generic;
using System.Numerics;

// ReSharper disable ConvertConstructorToMemberInitializers
// ReSharper disable InlineTemporaryVariable
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui;

public sealed class GuiHost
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
    
    public void NewFrame()
    {
        foreach (var window in windowOrder) {
            window.NewFrame();
        }
        input.NewFrame();
    }

    public void AddEvent(in SmEvent ev) => input.AddEvent(ev);
    
    public void AddMousePositionState(float x, float y)                 => input.AddMousePositionState(x, y);
    public void AddMouseButtonState  (SmMouseButton button, bool down)  => input.AddMouseButtonState(button, down);
    
    public void SetClientActions(ClientAction clientAction) {
        this.clientAction = clientAction ?? throw new ArgumentNullException(nameof(clientAction));
    }
    
    public void Dispose()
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