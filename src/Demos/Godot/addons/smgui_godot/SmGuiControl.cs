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
public partial class SmGuiControl : Control
{
    [Export] public Color               ClearColor          { get; set; } = new(0f, 0f, 0f);
             public GodotGuiBackend     Backend {
                                            get => guiBackend ??= CreateDefaultBackend();
                                            set => guiBackend = value;
                                        }
             public SmGuiApp?           App {
                                            get => app; 
                                            set => SetApp(value);
                                        }
             public static bool         IsPlayer => !Engine.IsEditorHint();
    
    private             GodotGuiBackend?    guiBackend;
    private             GodotBatch?         batch;
    private             SmGuiApp?           app;
    protected readonly  LocalHost           localHost = new();
    private             bool                appAssigned;
    private             int                 lastWidth;
    private             int                 lastHeight;
    private             Rid                 lastTextureRid;
    private readonly    GodotInputMouse     inputMouse;
    private             bool                receivedMouseInput;
    
    public SmGuiControl() {
        inputMouse = new GodotInputMouse(this);
    }
    
    private GodotGuiBackend CreateDefaultBackend() {
        var backend = new GodotGuiBackend(SmGuiSettings.DefaultGuiAssets, SmGuiSettings.GetPipeline());
        localHost.SetClientActions(new GodotClientAction(this));
        return backend;
    }
    
    private void SetApp(SmGuiApp? value) {
        app = value;
        appAssigned = true;
        localHost.SetClientActions(new GodotClientAction(this));
    }

    protected override void Dispose(bool disposing) {
        if (disposing) {
            App?.Shutdown();
            App = null;
            batch?.Dispose();
            batch = null;
            guiBackend?.Dispose();
            guiBackend = null;
        }
        base.Dispose(disposing);
    }

    // Called every frame. 'delta' is the elapsed time since the previous frame.
    public override void _Process(double delta)
    {
        using var stats = new FrameStatsScope(batch);

        var size = Size;
        int renderWidth  = (int)size.X;
        int renderHeight = (int)size.Y;

        var backend = Backend;
        if (!backend.pipeline.IsDisposed)
        {
            if (app == null && !appAssigned) {
                app = new DefaultGuiApp(new GuiContext(Backend, localHost));
            }
            batch ??= Backend.CreateBatch(localHost);
            localHost.NewFrame();

            app?.RenderApp(batch, renderWidth, renderHeight);
            
            batch.DrawCommandList(renderWidth, renderHeight, ClearColor);
            
            UpdateCanvasOutput(renderWidth, renderHeight);
            if (receivedMouseInput) {
                receivedMouseInput = false;
                inputMouse.SetMouseCursor(localHost);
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

    public override void _GuiInput(InputEvent ev) {
        receivedMouseInput = inputMouse.UpdateInput(localHost, ev);
        GodotInputKeys.UpdateInput(localHost, ev);
    }
}