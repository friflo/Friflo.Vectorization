using System;
using Friflo.SmGui;
using Friflo.SmGui.MonoGame;
using Microsoft.Xna.Framework;

namespace MonoGame;

// backend:  https://github.com/monogame/monogame
/// <summary>
/// Minimal <see cref="Game"/> implementation to create a <see href="https://docs.monogame.net/api/Microsoft.Xna.Framework.Game.html">MonoGame Game window</see>.<br/>
/// You can copy this class for customization or for using MonoGame-specific APIs.
/// </summary>
public class XnaWindow : Game
{
    private             AppHost?                host;
    private             MonoGameGuiBackend?     guiBackend;
    private             MonoGameBatch?          batch;
    private readonly    MonoGameInputMouse      inputMouse  = new();
    private readonly    MonoGameInputKeys       inputKeys   = new();
    private readonly    CreateGuiApp            createGuiApp;
    private readonly    GraphicsDeviceManager   graphics;

    public XnaWindow(string title, int width, int height, CreateGuiApp createGuiApp)
    {
        this.createGuiApp = createGuiApp;
        
        graphics = new GraphicsDeviceManager(this);
        IsMouseVisible = true;
        
        graphics.PreferredBackBufferWidth   = width;
        graphics.PreferredBackBufferHeight  = height;
        graphics.HardwareModeSwitch         = false;
        
        graphics.SynchronizeWithVerticalRetrace = false;    // disable VSync
        IsFixedTimeStep = false;                            // disable VSync
        InactiveSleepTime = TimeSpan.FromMilliseconds(1);   // optional: low latency message handling of remote clients
        
        Window.AllowUserResizing    = true;
        Window.Title                = title;
    }

    protected override void Initialize()
    {
        guiBackend  = new MonoGameGuiBackend(GraphicsDevice, new DefaultGuiAssets());
        host        = createGuiApp(guiBackend);
        batch       = guiBackend.CreateBatch(host.GuiHost);
        host.GuiHost.SetClientActions(new MonoGameClientAction(this, graphics));
        base.Initialize();
    }

    protected override void Update(GameTime gameTime)
    {
        host?.IterateSessions(); // set InactiveSleepTime = 1 ms for low latency message handling of remote clients
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        using var stats = new FrameStatsScope(batch);
        var device = GraphicsDevice;
        var color = host?.ClearValue ?? Color32.CornflowerBlue;
        device.Clear(color.AsXnaColor());
        
        var width   = device.PresentationParameters.BackBufferWidth;
        var height  = device.PresentationParameters.BackBufferHeight;
        var guiHost = host?.GuiHost;
        inputMouse.UpdateInput(guiHost);
        inputKeys.UpdateInput(guiHost);
        guiHost?.NewFrame();
        host?.RenderApp(batch!, width, height);
        batch?.DrawCommandList(device, 0, 0, width, height);
        inputMouse.SetMouseCursor(guiHost);

        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        host?.Shutdown();
        host = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
        
        base.UnloadContent();
    }
}