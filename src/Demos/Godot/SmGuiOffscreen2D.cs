using Demos.BasicDraw;
using Demos.BasicGui;
using Godot;
using Friflo.SmGui;
using Friflo.SmGui.Godot;


// backend:  https://github.com/godotengine/godot
public partial class SmGuiOffscreen2D : Node2D
{
    private GodotOffscreenGuiBackend? guiBackend;
    private GodotOffscreenBatch?      batch;
    private SmGuiApp?                 app;
    private Texture2Drd?              offscreenTexture;
    private int                       lastWidth;
    private int                       lastHeight;
    private Rid                       lastTextureRid;

    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
    {
        guiBackend       = new GodotOffscreenGuiBackend(new DefaultGuiAssets());
        batch            = guiBackend.CreateBatch();
        app              = new BasicGuiApp(guiBackend);
        // app           = new BasicDrawApp(guiBackend);
        offscreenTexture = new Texture2Drd();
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
        GodotInputMouse.SetMouseCursor(guiBackend);
    }

    private void UpdateCanvasOutput(int width, int height)
    {
        if (batch == null || offscreenTexture == null || width <= 0 || height <= 0) {
            return;
        }

        var rid = batch.TextureRid;
        if (!rid.IsValid) {
            return;
        }

        offscreenTexture.TextureRdRid = rid;

        bool sizeChanged = lastWidth != width || lastHeight != height;
        if (sizeChanged || lastTextureRid != rid) {
            lastWidth = width;
            lastHeight = height;
            lastTextureRid = rid;

            var canvasItem = GetCanvasItem();
            RenderingServer.CanvasItemClear(canvasItem);
            // Test positive height first to verify CanvasItem rendering before flipping
            RenderingServer.CanvasItemAddTextureRect(
                canvasItem,
                new Rect2(0, 0, width, height),
                offscreenTexture.GetRid());
        }
    }

    public override void _UnhandledInput(InputEvent ev) {
        GodotInputMouse.UpdateInput(guiBackend, ev);
    }

    public override void _ExitTree()
    {
        // Clean up rendering resources to prevent memory leaks
        batch?.Dispose();
        guiBackend?.Dispose();
        offscreenTexture?.Dispose();
    }
}