using Friflo.SmGui;

namespace Demos.HelloWorld;


public sealed class HelloGuiView : GuiView
{
    private             bool            enabled;
    private             float           sliderValue = 80;
    
    internal HelloGuiView(DemoResources _, ViewSession session) : base(session)
    { }
    
    public override void RenderView(SmBatch batch, int width, int height) {
        RenderGui(batch, width, height);
    }
    
    internal void RenderGui(SmBatch batch, int width, int height)
    {
        var gui = batch.BeginGui(width, height);
        using (gui.BeginWindow("Hello World", new(100, 100), new(500, 350)))
        {
            gui.Label("Label", Color32.Teal);
            gui.Checkbox("Check", ref enabled);
            gui.Slider("Slider", ref sliderValue, 0, 100);
            if (gui.Button("This view on github")) {
                gui.Action.OpenUrl("https://github.com/friflo/Friflo.Vectorization/blob/main/src/Demos/Apps/HelloWorld/View.cs");
            }
        }
    }
}