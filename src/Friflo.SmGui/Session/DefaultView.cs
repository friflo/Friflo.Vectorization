// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Session;

internal sealed class DefaultView : GuiView
{
    private DefaultView(ViewSession session) : base(session)
    { }
    
    internal static GuiView Create(ViewSession session) {
        return new DefaultView(session);
    }

    public override void RenderView(SmBatch batch, int width, int height)
    {
        var gui = batch.BeginGui(width, height);
        
        using (gui.BeginWindow("Info", new(100, 60), new(700, 500)))
        {
            gui.Label("Default remote GuiView");
            gui.Label("");
            gui.Label("Extend GuiView for a custom view");
            if (gui.Button("Example on GitHub")) {
                // TODO  use simple Hello View example
                gui.Action.OpenUrl("https://github.com/friflo/Friflo.Vectorization/blob/main/src/Demos/Apps/HelloWorld/View.cs");
            }
            gui.Label("");
            gui.Label("Try remote latency by dragging");
            gui.Label("Check: DevTools > Network > ws");
        }
    }
}