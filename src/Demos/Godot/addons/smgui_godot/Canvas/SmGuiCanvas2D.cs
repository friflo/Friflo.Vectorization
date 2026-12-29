// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Godot;

// ReSharper disable InconsistentNaming
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Godot;


// backend:  https://github.com/godotengine/godot
internal partial class SmGuiCanvas2D : Node2D
{
    private				GodotCanvasBackend? guiBackend;
    private 			GodotCanvasBatch?	batch;
#pragma warning disable CS0649 // Field is never assigned to, and will always have its default value
    public				SmGuiApp?           App;
    private readonly    LocalHost           localHost = new();
    private readonly    GodotInputMouse     inputMouse = null!;
    
    public SmGuiBackend CreateBackend(GuiHost host, IGuiAssets assets)
	{
		guiBackend       = new GodotCanvasBackend(assets);
		batch            = guiBackend.CreateBatch(host, SmBatch.DefaultVertexCount);
		return guiBackend;
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		using var stats = new FrameStatsScope(batch);
		
        // Get the current viewport size dynamically
        var viewportSize = GetViewportRect().Size;
        var width  = (int)viewportSize.X;
        var height = (int)viewportSize.Y;
        
        localHost.NewFrame();
        App?.RenderApp(batch!, width, height);
        
        var canvasTarget = GetCanvasItem();
        batch?.DrawCommandList(canvasTarget, 0, 0, width, height);
        inputMouse.SetMouseCursor(localHost);
	}
	
	public override void _UnhandledInput(InputEvent ev) {
		inputMouse.UpdateInput(localHost, ev);
		GodotInputKeys.UpdateInput(localHost, ev);
	}
    
    public override void _ExitTree()
    {
        // Clean up RenderingServer resources to prevent memory leaks
        batch?.FreeCanvasItems();
    }
}
