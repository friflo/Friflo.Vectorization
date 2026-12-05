using Friflo.SmGui;

namespace Demos.HelloWorld;


public sealed class HelloGuiView : GuiView
{
    private             bool            enabled;
    private             float           sliderValue = 80;
    
    internal HelloGuiView(DemoResources resources, ViewSession session) : base(session)
    { }
    
    public override void RenderView(SmBatch batch, int width, int height)
    {
        var gui = batch.BeginGui(width, height);
        using (gui.BeginWindow("Hello World", new(100, 100), new(600, 500)))
        {
            gui.Label("Try links below", Color32.Teal);
            gui.Checkbox("Check", ref enabled);
            gui.Slider("Slider", ref sliderValue, 0, 100);
            gui.Spacer();
            using (gui.BeginHorizontal()) {
                gui.Label("Source");
                if (gui.Button("GitHub")) {
                    gui.Action.OpenUrl("https://github.com/friflo/Friflo.Vectorization/blob/main/src/Demos/Apps/HelloWorld/View.cs");
                }
            }
            using (gui.BeginHorizontal()) {
                gui.Label("Remote");
                if (gui.Button("Web"))    gui.Action.OpenUrl(Session.Config.WebAppUrl);
                if (gui.Button("WebRTC")) gui.Action.OpenUrl(Session.Config.WebRtcAppUrl);
            }
        }
    }
}