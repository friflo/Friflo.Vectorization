// ReSharper disable CheckNamespace
// ReSharper disable ConvertToPrimaryConstructor
namespace Friflo.SmGui.Godot;


internal sealed class DefaultGuiView : GuiView
{
    private readonly    DefaultGuiApp app;
    private readonly    FramePerf   perf;
    
    internal DefaultGuiView(DefaultGuiApp app, ViewSession session) : base(session) {
        this.app = app;
        perf = new FramePerf(true);
    }
    
    public override void RenderView(SmBatch batch, int width, int height)
    {
        var gui = batch.BeginGui(width, height);
        using (gui.BeginWindow("Default GUI", new(50, 100), new(800, 450)))
        {
            gui.Label("Setup your custom GUI", Color32.Teal);
            gui.Label("Node > Extend Script ...");
            gui.Label("  Language: C#");
            gui.Label("  Template: SmGuiControl: Basic Gui");
            gui.Label("  Path:     res://TestGui.cs");
            gui.Label("     Click: Create");
        }
        
        using (gui.BeginWindow("Performance", new(900, 100), new(400, 600))) {
            perf.Render(gui);
        }
    }
}