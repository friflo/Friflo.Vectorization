using System;
using Godot;

// ReSharper disable MemberCanBeProtected.Global
// ReSharper disable InconsistentNaming
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


[Tool]
[GlobalClass]
// backend:  https://github.com/godotengine/godot
public partial class SmGuiOffscreen2D : Node2D
{
    [Export] public int         Width  { get => width;  set => width  = Math.Max(1, value); }
    [Export] public int         Height { get => height; set => height = Math.Max(1, value); }
    [Export] public bool        MatchViewportSize { get; set; }
             public SmGuiApp?   App;
    
    private GodotOffscreenGuiBackend? guiBackend;
    private GodotOffscreenBatch?      batch;
    private int                       lastWidth;
    private int                       lastHeight;
    private Rid                       lastTextureRid;
    private int                       width  = 1280;
    private int                       height = 720;


    // Called when the node enters the scene tree for the first time.
    /* public override void _Ready()
    {
        guiBackend       = new GodotOffscreenGuiBackend(new DefaultGuiAssets());
        guiBackend.SetClientActions(new GodotClientAction(this));
        batch            = guiBackend.CreateBatch();
        app              = new BasicGuiApp(guiBackend);
        // app           = new BasicDrawApp(guiBackend);
    } */
    
    public SmGuiBackend CreateBackend(IGuiAssets assets)
    {
        guiBackend       = new GodotOffscreenGuiBackend(assets);
        guiBackend.SetClientActions(new GodotClientAction(this));
        batch            = guiBackend.CreateBatch();
        // app              = new BasicGuiApp(guiBackend);
        // app           = new BasicDrawApp(guiBackend);
        return guiBackend;
    }

    // Called every frame. 'delta' is the elapsed time since the previous frame.
    public override void _Process(double delta)
    {
        using var stats = new FrameStatsScope(batch);

        int renderWidth  = width;
        int renderHeight = height;

        if (MatchViewportSize) {
            // Get the current viewport size dynamically
            var viewportSize = GetViewportRect().Size;
            renderWidth  = (int)viewportSize.X;
            renderHeight = (int)viewportSize.Y;
        }

        if (guiBackend != null && batch != null) {
            guiBackend.NewFrame();
            App?.RenderApp(batch, renderWidth, renderHeight);
            
            var clearColor = new Color(0f, 0f, 0f);
            batch.DrawCommandList(renderWidth, renderHeight, clearColor);
            
            UpdateCanvasOutput(renderWidth, renderHeight);
            if (!Engine.IsEditorHint()) {
                GodotInputMouse.SetMouseCursor(guiBackend);
            }
        }
    }

    private void UpdateCanvasOutput(int width, int height)
    {
        if (batch == null || batch.OutputTexture == null || width <= 0 || height <= 0) {
            lastWidth = 0;
            lastHeight = 0;
            return;
        }

        var rid = batch.TextureRid;
        var texRid = batch.OutputTexture.GetRid();
        if (!rid.IsValid || !texRid.IsValid) {
            lastWidth = 0;
            lastHeight = 0;
            return;
        }

        // Refresh canvas item whenever dimensions or texture RID change, or during editor resizes
        bool sizeChanged = lastWidth != width || lastHeight != height;
        if (sizeChanged || lastTextureRid != rid || lastTextureRid != texRid || Engine.IsEditorHint()) {
            lastWidth       = width;
            lastHeight      = height;
            lastTextureRid  = texRid;

            var canvasItem = GetCanvasItem();
            RenderingServer.CanvasItemClear(canvasItem);
            RenderingServer.CanvasItemAddTextureRect(canvasItem, new Rect2(0, 0, width, height), texRid);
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
        App?.Dispose();
        guiBackend?.Dispose();
    }
}