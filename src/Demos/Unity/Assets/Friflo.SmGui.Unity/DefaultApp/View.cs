// ReSharper disable CheckNamespace
// ReSharper disable ConvertToPrimaryConstructor
namespace Friflo.SmGui.Unity;


internal sealed class DefaultGuiView : GuiView
{
    private readonly    DefaultGuiApp   app;
    private readonly    FramePerf       perf;
    
    internal DefaultGuiView(DefaultGuiApp app, ViewSession session) : base(session) {
        this.app = app;
        perf = new FramePerf(true);
    }
    
    public override void RenderView(SmBatch batch, int width, int height)
    {
        var gui = batch.BeginGui(width, height);
        using (gui.BeginWindow("Default GUI", new(25, 150), new(600, 250)))
        {
            gui.Label("Setup your custom GUI", Color32.Teal);
            gui.Label("At 'New Script'  Click 'Create'");
        }
        
        using (gui.BeginWindow("Performance", new(650, 100), new(400, 600))) {
            perf.Render(gui);
        }
    }
}