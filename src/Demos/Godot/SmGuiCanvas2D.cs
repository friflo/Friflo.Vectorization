using Demos.BasicGui;
using Godot;
using Friflo.SmGui;
using Friflo.SmGui.Godot;


// backend:  https://github.com/godotengine/godot
public partial class SmGuiCanvas2D : Node2D
{
    private GodotCanvasBackend? guiBackend;
    private GodotCanvasBatch?	batch;
    private SmGuiApp?           app;
    
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
        guiBackend  = new GodotCanvasBackend(new DefaultGuiAssets());
        batch       = guiBackend.CreateBatch();
        app         = new BasicGuiApp(guiBackend);
        // app         = new BasicDrawApp(guiBackend);
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		return;
		using var stats = new FrameStatsScope(batch);
		
        // Get the current viewport size dynamically
        var viewportSize = GetViewportRect().Size;
        var width  = (int)viewportSize.X;
        var height = (int)viewportSize.Y;
        
        guiBackend?.NewFrame();
        app?.RenderApp(batch!, width, height);
        
        var canvasTarget = GetCanvasItem();
        batch?.DrawCommandList(canvasTarget, 0, 0, width, height);
        GodotInputMouse.SetMouseCursor(guiBackend);
	}
	
	public override void _UnhandledInput(InputEvent ev) {
		GodotInputMouse.UpdateInput(guiBackend, ev);
		GodotInputKeys.UpdateInput(guiBackend, ev);
	}
    
    public override void _ExitTree()
    {
        // Clean up RenderingServer resources to prevent memory leaks
        batch?.FreeCanvasItems();
    }
}
