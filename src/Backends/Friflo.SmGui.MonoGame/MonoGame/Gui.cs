// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

// ReSharper disable UnusedMember.Global
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.MonoGame;


/// <summary>
/// Utility class to integrate <b>SmGui</b> in a <b>MonoGame</b> <see cref="Game"/> instance.
/// </summary>
public sealed class MonoGameGui
{
    public              ClientAction        ClientAction { get => localHost.ClientAction; set => localHost.ClientAction = value; }
    public              SmGuiApp?           App          { get; private set; }

    private readonly    LocalHost           localHost = new();
    private readonly    MonoGameInput       input     = new();
    private             MonoGameGuiBackend? guiBackend;
    private             MonoGameBatch?      batch;
    private readonly    CreateGuiApp        createGuiApp;
    
    public MonoGameGui(CreateGuiApp createGuiApp) {
        this.createGuiApp = createGuiApp;
    }
    
    public void Initialize(GraphicsDevice graphicsDevice, IGuiAssets assets)
    {
        guiBackend  = new MonoGameGuiBackend(graphicsDevice, assets);
        App         = createGuiApp(new GuiContext(guiBackend, localHost));
        batch       = guiBackend.CreateBatch(localHost, SmBatch.DefaultVertexCount);
    }

    public void Draw(GraphicsDevice device)
    {
        using var stats = new FrameStatsScope(batch);
        
        var width   = device.PresentationParameters.BackBufferWidth;
        var height  = device.PresentationParameters.BackBufferHeight;
        
        input.UpdateInput(localHost);
        localHost.NewFrame();
        
        App?.RenderApp(batch!, width, height);
        batch?.DrawCommandList(device, 0, 0, width, height);
        
        input.SetMouseCursor(localHost);
    }

    public void Dispose()
    {
        localHost.Shutdown(App);
        App = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
    }
}
