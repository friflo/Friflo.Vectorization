// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Rl = Raylib_cs.Raylib;
// ReSharper disable UnusedMember.Global
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Raylib;


/// <summary>
/// Utility class to integrate <b>SmGui</b> in <b>Raylib</b>.
/// </summary>
public sealed class RaylibGui
{
    public              ClientAction        ClientAction { get => localHost.ClientAction; set => localHost.ClientAction = value; }
    public              SmGuiApp?           App          { get; private set; }
    public              SmGuiBackend?       Backend      => guiBackend;

    private readonly    LocalHost           localHost = new();
    private readonly    RaylibInput         input     = new();
    private             RaylibGuiBackend?   guiBackend;
    private             RaylibBatch?        batch;
    private readonly    CreateGuiApp        createGuiApp;
    
    public RaylibGui(CreateGuiApp createGuiApp) {
        this.createGuiApp = createGuiApp;
    }
    
    public void Initialize(IGuiAssets assets)
    {
        guiBackend  = new RaylibGuiBackend(assets);
        App         = createGuiApp(new GuiContext(guiBackend, localHost));
        batch       = guiBackend.CreateBatch(localHost, SmBatch.DefaultVertexCount);
    }

    public void Draw(int width, int height)
    {
        using var stats = new FrameStatsScope(batch);
        
        input.UpdateInput(localHost);
        localHost.NewFrame();
        
        App?.RenderApp(batch!, width, height);
        if (!Rl.IsWindowReady()) {
            return;
        }
        batch?.DrawCommandList(0, 0, width, height);
        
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
