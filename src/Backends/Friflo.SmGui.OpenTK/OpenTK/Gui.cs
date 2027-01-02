// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using OpenTK.Windowing.Common.Input;
using OpenTK.Windowing.Desktop;

// ReSharper disable UnusedMember.Global
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.OpenTK;


/// <summary>
/// Utility class to integrate <b>SmGui</b> in a <b>OpenTK</b> <see cref="GameWindow"/> instance.
/// </summary>
public sealed class OpenTkGui
{
    public              ClientAction        ClientAction { get => localHost.ClientAction; set => localHost.ClientAction = value; }
    public              SmGuiApp?           App          { get; private set; }

    private readonly    LocalHost           localHost = new();
    private readonly    OpenTkInput         input     = new();
    private             OpenTkGuiBackend?   guiBackend;
    private             OpenTkBatch?        batch;
    private readonly    CreateGuiApp        createGuiApp;
    
    public OpenTkGui(CreateGuiApp createGuiApp) {
        this.createGuiApp = createGuiApp;
    }
    
    public void Initialize(IGuiAssets assets)
    {
        guiBackend  = new OpenTkGuiBackend(assets);
        App         = createGuiApp(new GuiContext(guiBackend, localHost));
        batch       = guiBackend.CreateBatch(localHost, SmBatch.DefaultVertexCount);
    }

    public void Draw(NativeWindow window)
    {
        using var stats = new FrameStatsScope(batch);
        
        var width  = window.ClientSize.X;
        var height = window.ClientSize.Y;
        
        input.UpdateInput(localHost, window);
        localHost.NewFrame();
        
        App?.RenderApp(batch!, width, height);
        batch?.DrawCommandList(width, height);
        
        input.SetMouseCursor(localHost, window);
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
    
    public WindowIcon? LoadOpenTkIcon()
    {
        var assets = guiBackend?.Assets;
        if (assets == null) {
            return null;
        }
        var imageName = "Friflo.SmGui.OpenTK.Assets.opentk-blue-hexagon.png";
        using var stream = typeof(OpenTkTexture).Assembly.GetManifestResourceStream(imageName)!;
        var imageAsset = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);
        var image = new Image(imageAsset.width, imageAsset.height, imageAsset.data);
        return new WindowIcon(image);
    }
}
