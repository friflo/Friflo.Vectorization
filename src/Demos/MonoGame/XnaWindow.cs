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
    private readonly    MonoGameGui gui;

    public XnaWindow(string title, int width, int height, CreateGuiApp createGuiApp)
    {
        var graphics = new GraphicsDeviceManager(this);
        IsMouseVisible = true;
        
        graphics.PreferredBackBufferWidth   = width;
        graphics.PreferredBackBufferHeight  = height;
        graphics.HardwareModeSwitch         = false;
        
        graphics.SynchronizeWithVerticalRetrace = false;    // disable VSync
        IsFixedTimeStep = false;                            // disable VSync
        InactiveSleepTime = TimeSpan.FromMilliseconds(1);   // optional: low latency message handling of remote clients
        
        Window.AllowUserResizing    = true;
        Window.Title                = $"{title} - {PlatformInfo.GraphicsBackend}";
        
        gui = new MonoGameGui(createGuiApp) { ClientAction = new MonoGameClientAction(this, graphics) };
    }

    protected override void Initialize()
    {
        gui.Initialize(GraphicsDevice, new DefaultGuiAssets());
        base.Initialize();
    }

    protected override void Update(GameTime gameTime)
    {
        gui.App?.SessionLoop.IterateSessions(); // set InactiveSleepTime = 1 ms for low latency message handling of remote clients
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        var color = gui.App?.ClearValue ?? Color32.CornflowerBlue;
        GraphicsDevice.Clear(color.AsXnaColor());
        gui.Draw(GraphicsDevice);
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        gui.Dispose();
        base.UnloadContent();
    }
}