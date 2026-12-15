using Demos.BasicDraw;
using Demos.BasicGui;
using Godot;
using Friflo.SmGui;
using Friflo.SmGui.Godot;


// backend:  https://github.com/godotengine/godot
[GlobalClass][Tool]
public partial class SmGuiOffscreen2D : Node2D
{
    private GodotOffscreenGuiBackend? guiBackend;
    private GodotOffscreenBatch?      batch;
    private SmGuiApp?                 app;
    private int                       lastWidth;
    private int                       lastHeight;
    private Rid                       lastTextureRid;

    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
    {
        if (Engine.IsEditorHint()) {
            return;
        }
        guiBackend       = new GodotOffscreenGuiBackend(new DefaultGuiAssets());
        batch            = guiBackend.CreateBatch();
        app              = new BasicGuiApp(guiBackend);
        // app           = new BasicDrawApp(guiBackend);
    }

    // Called every frame. 'delta' is the elapsed time since the previous frame.
    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint()) {
            return;
        }
        using var stats = new FrameStatsScope(batch);

        // Get the current viewport size dynamically
        var viewportSize = GetViewportRect().Size;
        var width  = (int)viewportSize.X;
        var height = (int)viewportSize.Y;

        if (guiBackend != null && batch != null) {
            guiBackend.NewFrame();
            app?.RenderApp(batch, width, height);
            
            var clearColor = new Color(0f, 0f, 0f);
            batch.DrawCommandList(width, height, clearColor);
            
            UpdateCanvasOutput(width, height);
            GodotInputMouse.SetMouseCursor(guiBackend);
        }
    }

    private void UpdateCanvasOutput(int width, int height)
    {
        if (batch == null || batch.OutputTexture == null || width <= 0 || height <= 0) {
            return;
        }

        var rid = batch.TextureRid;
        if (!rid.IsValid) {
            return;
        }

        bool sizeChanged = lastWidth != width || lastHeight != height;
        if (sizeChanged || lastTextureRid != rid) {
            lastWidth       = width;
            lastHeight      = height;
            lastTextureRid  = rid;

            var canvasItem = GetCanvasItem();
            RenderingServer.CanvasItemClear(canvasItem);
            RenderingServer.CanvasItemAddTextureRect(canvasItem, new Rect2(0, 0, width, height), batch.OutputTexture.GetRid());
        }
    }

    public override void _UnhandledInput(InputEvent ev) {
        if (Engine.IsEditorHint()) {
            return;
        }
        GodotInputMouse.UpdateInput(guiBackend, ev);
        GodotInputKeys.UpdateInput(guiBackend, ev);
    }

    public override void _ExitTree()
    {
        batch?.Dispose();
        app?.Dispose();
        guiBackend?.Dispose();
    }
}