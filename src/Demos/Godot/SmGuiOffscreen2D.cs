using Demos.BasicGui;
using Godot;
using Friflo.SmGui;
using Friflo.SmGui.Godot;


// backend:  https://github.com/godotengine/godot
public partial class SmGuiOffscreen2D : Node2D
{
    private GodotOffscreenGuiBackend?	guiBackend;
    private GodotOffscreenBatch?		batch;
    private SmGuiApp?					app;
    private ImageTexture?				offscreenTexture;
    private int							lastWidth;
    private int							lastHeight;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
        guiBackend  = new GodotOffscreenGuiBackend(new DefaultGuiAssets());
        batch       = guiBackend.CreateBatch();
        app         = new BasicGuiApp(guiBackend);
        // app         = new BasicDrawApp(guiBackend);
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		using var stats = new FrameStatsScope(batch);

        // Get the current viewport size dynamically
        var viewportSize = GetViewportRect().Size;
        var width  = (int)viewportSize.X;
        var height = (int)viewportSize.Y;

        guiBackend?.NewFrame();
        app?.RenderApp(batch!, width, height);

        batch?.DrawCommandList(width, height);
        UpdateCanvasOutput(width, height);
        GodotInput.SetMouseCursor(guiBackend);
	}

	private void UpdateCanvasOutput(int width, int height)
	{
		if (batch == null || guiBackend?.rd == null || width <= 0 || height <= 0) {
			return;
		}

		var rid = batch.TextureRid;
		if (!rid.IsValid) {
			return;
		}

		// Read back offscreen color texture and update ImageTexture for CanvasItem rendering
		var bytes = guiBackend.rd.TextureGetData(rid, 0);
		if (bytes == null || bytes.Length == 0) {
			return;
		}

		var image = Image.CreateFromData(width, height, false, Image.Format.Rgba8, bytes);
		if (offscreenTexture == null) {
			offscreenTexture = ImageTexture.CreateFromImage(image);
		} else if (lastWidth != width || lastHeight != height) {
			offscreenTexture.SetImage(image);
		} else {
			offscreenTexture.Update(image);
		}

		if (lastWidth != width || lastHeight != height) {
			lastWidth  = width;
			lastHeight = height;
			var canvasItem = GetCanvasItem();
			RenderingServer.CanvasItemClear(canvasItem);
			RenderingServer.CanvasItemAddTextureRect(canvasItem, new Rect2(0, 0, width, height), offscreenTexture.GetRid());
		}
	}

	public override void _UnhandledInput(InputEvent ev) {
		GodotInput.UpdateInput(guiBackend, ev);
	}

    public override void _ExitTree()
    {
        // Clean up rendering resources to prevent memory leaks
        batch?.Dispose();
        guiBackend?.Dispose();
        offscreenTexture?.Dispose();
    }
}