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
    private readonly KniGui kniGui;

    public XnaWindow(string title, int width, int height, CreateGuiApp createGuiApp)
    {
        IsMouseVisible = true;
        
        var graphics = new GraphicsDeviceManager(this);
        graphics.PreferredBackBufferWidth       = width;
        graphics.PreferredBackBufferHeight      = height;
        graphics.HardwareModeSwitch             = false;
        graphics.GraphicsProfile                = GraphicsProfile.HiDef;
        graphics.SynchronizeWithVerticalRetrace = false;    // disable VSync
        IsFixedTimeStep = false;                            // disable VSync
        InactiveSleepTime = TimeSpan.FromMilliseconds(1);   // optional: low latency message handling of remote clients
        
        Window.AllowUserResizing    = true;
        Window.Title                = title;
        
        kniGui = new KniGui(createGuiApp) { ClientAction = new KniClientAction(this, graphics) };
    }

    protected override void Initialize()
    {
        Window.Title = $"{Window.Title} - {GraphicsDevice.Adapter.Backend}";
        kniGui.Initialize(GraphicsDevice, new DefaultGuiAssets());
        base.Initialize();
    }
    
    protected override void Update(GameTime gameTime)
    {
        kniGui.App?.SessionLoop.IterateSessions(); // set InactiveSleepTime = 1 ms for low latency message handling of remote clients
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        var color = kniGui.App?.ClearValue ?? 0x775f08ff;   // original Color: 0xffcc10ff
        GraphicsDevice.Clear(color.AsXnaColor());
        kniGui.Draw(GraphicsDevice);
        base.Draw(gameTime);
    }

    protected override void Dispose(bool disposing) {
        kniGui.Dispose();

        base.Dispose(disposing);
    }
}