using System;
using Friflo.SmGui;
using Friflo.SmGui.KNI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace KNI;

// backend:  https://github.com/kniEngine/kni
/// <summary>
/// Minimal <see cref="Game"/> implementation to create a <see href="https://docs.monogame.net/api/Microsoft.Xna.Framework.Game.html">MonoGame Game window</see>.<br/>
/// You can copy this class for customization or for using MonoGame-specific APIs.
/// </summary>
public class XnaWindow : Game
{
    private             SmGuiApp?               app;
    private             KniGuiBackend?          guiBackend;
    private             KniBatch?               batch;
    private readonly    KniInputMouse           inputMouse  = new();
    private readonly    KniInputKeys            inputKeys   = new();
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
        graphics.GraphicsProfile            = GraphicsProfile.HiDef;
        
        graphics.SynchronizeWithVerticalRetrace = false;    // disable VSync
        IsFixedTimeStep = false;                            // disable VSync
        InactiveSleepTime = TimeSpan.FromMilliseconds(1);   // optional: low latency message handling of remote clients
        
        Window.AllowUserResizing    = true;
        Window.Title                = title;
    }

    protected override void Initialize()
    {
        guiBackend  = new KniGuiBackend(GraphicsDevice, new DefaultGuiAssets());
        app         = createGuiApp(guiBackend);
        batch       = guiBackend.CreateBatch(app.GuiHost);
        app.GuiHost.SetClientActions(new KniClientAction(this, graphics));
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
        var color = app?.ClearValue ?? 0x775f08ff;   // original Color: 0xffcc10ff
        device.Clear(color.AsXnaColor());
        
        var width   = device.PresentationParameters.BackBufferWidth;
        var height  = device.PresentationParameters.BackBufferHeight;
        var guiHost = app?.GuiHost;
        inputMouse.UpdateInput(guiHost);
        inputKeys.UpdateInput(guiHost);
        guiHost?.NewFrame();
        app?.RenderApp(batch!, width, height);
        batch?.DrawCommandList(device, 0, 0, width, height);
        inputMouse.SetMouseCursor(guiHost);

        base.Draw(gameTime);
    }

    protected override void Dispose(bool disposing) {
        app?.Shutdown();
        app = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
        base.Dispose(disposing);
    }
}