using Friflo.SmGui;

namespace Demos.BasicDraw;


public sealed class BasicDrawApp : SmGuiApp
{
    private  readonly   BasicDrawView   localView;
    private  readonly   DemoResources   resources;
    
    public BasicDrawApp(SmGuiBackend backend) : base(backend)
    {
        resources = new DemoResources(backend);
        // assign view factory for remote session
        ViewFactory = session => {
            session.Timer.Enabled = true; // gui view has animation so enable 60 Hz timer
            return new BasicDrawView(resources, session);
        };
        localView = new BasicDrawView(resources, SessionLoop.CreateLocalSession());
    }

    public override void Dispose() {
        resources.Dispose();
    }
    
    public override void RenderApp(SmBatch batch,  int width, int height)
    {
        SessionLoop.IterateSessions();
        localView.RenderGui(batch, width, height);
    }
}
