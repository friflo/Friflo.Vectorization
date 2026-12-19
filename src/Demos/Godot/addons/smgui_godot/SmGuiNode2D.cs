using System;
using Godot;

// ReSharper disable EmptyConstructor
// ReSharper disable ReplaceWithFieldKeyword
// ReSharper disable ConvertToAutoProperty
// ReSharper disable MergeIntoPattern
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global
// ReSharper disable MemberCanBeProtected.Global
// ReSharper disable InconsistentNaming
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


// backend:  https://github.com/godotengine/godot
[Tool]
[GlobalClass, Icon("res://addons/smgui_godot/icons/friflo.svg")]
public partial class SmGuiNode2D : Node2D
{
    [Export] public int                 Width  { get => width;  set => width  = Math.Max(1, value); }
    [Export] public int                 Height { get => height; set => height = Math.Max(1, value); }
    [Export] public bool                MatchViewportSize   { get; set; }
    [Export] public Color               ClearColor          { get; set; } = new(0f, 0f, 0f);
             public GodotGuiBackend     Backend {
                                            get => guiBackend ??= SmGuiSettings.Instance;
                                            set => guiBackend = value;
                                        }
             public SmGuiApp?           App {
                                            get => app; 
                                            set { app = value; appAssigned = true; }
                                        }
             public static bool         IsPlayer => !Engine.IsEditorHint();
    
    private             GodotGuiBackend?    guiBackend;
    private             GodotBatch?         batch;
    private             SmGuiApp?           app;
    private             bool                appAssigned;
    private             int                 lastWidth;
    private             int                 lastHeight;
    private             Rid                 lastTextureRid;
    private             int                 width  = 1280;
    private             int                 height = 720;
    private readonly    GodotInputMouse     inputMouse = new();
    
    public SmGuiNode2D() { }

    protected override void Dispose(bool disposing) {
        if (disposing) {
            App?.Dispose();
            App = null;
            batch?.Dispose();
            batch = null;
        }
        base.Dispose(disposing);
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

        var backend = Backend;
        if (!backend.IsDisposed)
        {
            batch ??= Backend.CreateBatch();
            backend.NewFrame();
            if (app == null && !appAssigned) {
                app = new DefaultGuiApp(Backend);
            }
            app?.RenderApp(batch, renderWidth, renderHeight);
            
            batch.DrawCommandList(renderWidth, renderHeight, ClearColor);
            
            UpdateCanvasOutput(renderWidth, renderHeight);
            if (!Engine.IsEditorHint()) {
                inputMouse.SetMouseCursor(backend);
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
        inputMouse.UpdateInput(guiBackend, ev);
        GodotInputKeys.UpdateInput(guiBackend, ev);
    }
}