using Friflo.SmGui;

namespace Demos.BasicDraw;


public sealed class BasicDrawApp : SmGuiApp
{
    private  readonly   BasicDrawView   localView;
    private  readonly   DemoResources   resources;
    
    public BasicDrawApp(GuiContext cx) : base(cx)
    {
        resources = new DemoResources(cx.backend);
        // assign view factory for remote sessions
        ViewFactory = session => new BasicDrawView(resources, session);
        localView = new BasicDrawView(resources, CreateLocalSession());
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
