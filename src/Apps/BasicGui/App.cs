using Friflo.SmGui;

namespace Demos.BasicGui;


public sealed class BasicGuiApp : SmGuiApp
{
    private  readonly   BasicGuiView    localView;
    internal readonly   DemoResources   resources;
    internal            float           sharedSlider = 0.8f;

    public BasicGuiApp(GuiContext cx) : base(cx)
    {
        resources   = new DemoResources(cx.Backend);
        // assign view factory for remote sessions
        ViewFactory = session => new BasicGuiView(this, session);
        localView   = new BasicGuiView(this, CreateLocalSession());
    }

    protected override void Dispose() {
        resources.Dispose();
    }
    
    public override void RenderApp(SmBatch batch,  int width, int height)
    {
        SessionLoop.IterateSessions();
        localView.RenderGui(batch, width, height);
    }
}
