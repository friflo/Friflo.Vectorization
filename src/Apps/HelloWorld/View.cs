using Friflo.SmGui;

// ReSharper disable ConvertToPrimaryConstructor
namespace Demos.HelloWorld;


public sealed class HelloGuiView : GuiView
{
    private             float       sessionSlider = 80;
    private readonly    HelloGuiApp app;
    private readonly    FramePerf   perf;
    
    public HelloGuiView(HelloGuiApp app, ViewSession session) : base(session) {
        this.app = app;
        perf = new FramePerf(!session.UiType.IsWeb());
    }
    
    public override void RenderView(SmBatch batch, int width, int height)
    {
        var gui = batch.BeginGui(width, height);
        using (gui.BeginWindow("Hello World", new(50, 100), new(600, 450)))
        {
            gui.Label("Drag sliders in two sessions", Color32.Teal);
            gui.Spacer();
            using (gui.BeginHorizontal()) {
                gui.SetNextDefaultFocus();
                if (gui.Slider("Shared",  ref app.sharedSlider, 0, 100)) Session.SetAppDirty();
                gui.Label("shared state");
            }
            using (gui.BeginHorizontal()) {
                gui.Slider("Session",     ref sessionSlider,    0, 100);
                gui.Label("session state");
            }
            gui.Spacer();
            using (gui.BeginHorizontal()) {
                gui.Label("Source");
                if (gui.Button("GitHub")) {
                    gui.Action.OpenUrl("https://github.com/friflo/Friflo.Vectorization/blob/main/src/Apps/HelloWorld/View.cs");
                }
            }
            using (gui.BeginHorizontal()) {
                gui.Label("Remote");
                if (gui.Button("Web"))    gui.Action.OpenUrl(Session.Config.WebApp.Url);
                if (gui.Button("WebRTC")) gui.Action.OpenUrl(Session.Config.WebRtcApp.Url);
            }
        }
        
        using (gui.BeginWindow("Performance", new(700, 100), new(400, 500))) {
            perf.Render(gui);
        }
    }
}