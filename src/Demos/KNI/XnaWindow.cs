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
    private             AppHost?                host;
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
        host        = createGuiApp(guiBackend);
        batch       = guiBackend.CreateBatch(host.GuiHost);
        host.GuiHost.SetClientActions(new KniClientAction(this, graphics));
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
        var color = host?.ClearValue ?? 0x775f08ff;   // original Color: 0xffcc10ff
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

    protected override void Dispose(bool disposing) {
        host?.Shutdown();
        host = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
        base.Dispose(disposing);
    }
}