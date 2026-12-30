using System;
using Friflo.SmGui;
using Friflo.SmGui.MonoGame;
using Microsoft.Xna.Framework;
using MonoGame.Framework.Utilities;

namespace MonoGame;

// backend:  https://github.com/monogame/monogame
/// <summary>
/// Minimal <see cref="Game"/> implementation to create a <see href="https://docs.monogame.net/api/Microsoft.Xna.Framework.Game.html">MonoGame Game window</see>.<br/>
/// You can copy this class for customization or for using MonoGame-specific APIs.
/// </summary>
public class XnaWindow : Game
{
    private             SmGuiApp?               app;
    private readonly    LocalHost               localHost = new();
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
        Window.Title                = $"{title} - {PlatformInfo.GraphicsBackend}";
    }

    protected override void Initialize()
    {
        guiBackend  = new MonoGameGuiBackend(GraphicsDevice, new DefaultGuiAssets());
        app         = createGuiApp(new GuiContext(guiBackend, localHost));
        batch       = guiBackend.CreateBatch(localHost, SmBatch.DefaultVertexCount);
        localHost.SetClientActions(new MonoGameClientAction(this, graphics));
        base.Initialize();
    }

    protected override void Update(GameTime gameTime)
    {
        app?.SessionLoop.IterateSessions(); // set InactiveSleepTime = 1 ms for low latency message handling of remote clients
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        using var stats = new FrameStatsScope(batch);
        var device = GraphicsDevice;
        var color = app?.ClearValue ?? Color32.CornflowerBlue;
        device.Clear(color.AsXnaColor());
        
        var width   = device.PresentationParameters.BackBufferWidth;
        var height  = device.PresentationParameters.BackBufferHeight;
        inputMouse.UpdateInput(localHost);
        inputKeys.UpdateInput(localHost);
        localHost.NewFrame();
        app?.RenderApp(batch!, width, height);
        batch?.DrawCommandList(device, 0, 0, width, height);
        inputMouse.SetMouseCursor(localHost);

        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        app?.Shutdown();
        app = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
        
        base.UnloadContent();
    }
}