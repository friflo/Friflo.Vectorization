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
    private readonly RaylibGui gui;

    public RaylibWindow(string title, int width, int height, CreateGuiApp createGuiApp)
    {
        Rl.SetConfigFlags(ConfigFlags.ResizableWindow);
        Rl.SetTraceLogLevel(TraceLogLevel.None);
        Rl.InitWindow(width, height, $"{title} - {Rlgl.GetVersion()}");
        gui = new RaylibGui(createGuiApp) { ClientAction = new RaylibClientAction() }; 
    }
    
    private void SetWindowIcon()
    {
        using var stream  = typeof(RaylibGuiBackend).Assembly.GetManifestResourceStream("Friflo.SmGui.Raylib.Assets.raylib-cs.png")!;
        var texture = gui.Backend?.LoadTexture(stream, "raylib-cs").AsGpuTexture();
        var image = Rl.LoadImageFromTexture(texture!.Texture2D);
        Rl.SetWindowIcon(image);
    }

    public void Run()
    {
        gui.Initialize(new DefaultGuiAssets());
        SetWindowIcon();

        while (!Rl.WindowShouldClose())
        {
            Draw();
        }
    }

    private void Draw()
    {
        Rl.BeginDrawing();
        var color = gui.App?.ClearValue ?? 0xBA64D2ff; // 0xACACACFF / 0xE4B9F1FF
        Rl.ClearBackground(color.AsRaylibColor());
        
        var width   = Rl.GetScreenWidth();
        var height  = Rl.GetScreenHeight();
        gui.Draw(width, height);
        
        Rl.EndDrawing();
    }

    public void Dispose()
    {
        if (Rl.IsWindowReady()) {
            Rl.CloseWindow();
        }
        gui.Dispose();
    }
}