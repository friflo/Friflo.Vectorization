using System;
using Friflo.SmGui;
using Friflo.SmGui.Raylib;
using Raylib_cs;
using Rl = Raylib_cs.Raylib;

// ReSharper disable CheckNamespace
// ReSharper disable ConvertToPrimaryConstructor
namespace Raylib;

// backend:  https://github.com/raylib-cs/raylib-cs
/// <summary>
/// Minimal implementation to create a <see href="https://github.com/raylib-cs/raylib-cs#hello-world">raylib window</see>.<br/>
/// You can copy this class for customization or for using raylib-specific APIs.
/// </summary>
public class RaylibWindow : IDisposable
{
    private             SmGuiApp?           app;
    private readonly    LocalHost           localHost = new();
    private             RaylibGuiBackend?   guiBackend;
    private             RaylibBatch?        batch;
    private readonly    RaylibInputMouse    inputMouse  = new();
    private readonly    RaylibInputKeys     inputKeys   = new();
    private readonly    CreateGuiApp        createGuiApp;

    public RaylibWindow(string title, int width, int height, CreateGuiApp createGuiApp)
    {
        this.createGuiApp = createGuiApp;
        Rl.SetConfigFlags(ConfigFlags.ResizableWindow);
        Rl.SetTraceLogLevel(TraceLogLevel.None);
        Rl.InitWindow(width, height, $"{title} - {Rlgl.GetVersion()}");
    }
    
    private void SetWindowIcon()
    {
        using var stream  = typeof(RaylibGuiBackend).Assembly.GetManifestResourceStream("Friflo.SmGui.Raylib.Assets.raylib-cs.png")!;
        var texture = guiBackend!.LoadTexture(stream, "raylib-cs").AsGpuTexture();
        var image = Rl.LoadImageFromTexture(texture.Texture2D);
        Rl.SetWindowIcon(image);
    }

    public void Run()
    {
        guiBackend  = new RaylibGuiBackend(new DefaultGuiAssets());
        app         = createGuiApp(new GuiContext(guiBackend, localHost));
        batch       = guiBackend.CreateBatch(localHost, SmBatch.DefaultVertexCount);
        localHost.SetClientActions(new RaylibClientAction());
        SetWindowIcon();

        while (!Rl.WindowShouldClose())
        {
            Draw();
        }
    }

    private void Draw()
    {
        using var stats = new FrameStatsScope(batch);
        Rl.BeginDrawing();
        var color = app?.ClearValue ?? 0xBA64D2ff; // 0xACACACFF / 0xE4B9F1FF
        Rl.ClearBackground(color.AsRaylibColor());

        var width   = Rl.GetScreenWidth();
        var height  = Rl.GetScreenHeight();
        inputMouse.UpdateInput(localHost);
        inputKeys.UpdateInput(localHost);
        localHost.NewFrame();
        app?.RenderApp(batch!, width, height);
        if (!Rl.IsWindowReady()) {
            return;
        }
        batch?.DrawCommandList(0, 0, width, height);
        inputMouse.SetMouseCursor(localHost);
        
        Rl.EndDrawing();
    }

    public void Dispose()
    {
        if (Rl.IsWindowReady()) {
            Rl.CloseWindow();
        }
        app?.Shutdown();
        app = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
    }
}