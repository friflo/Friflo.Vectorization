using Friflo.SmGui;

namespace Demos.BasicGui;


public sealed class BasicGuiApp : SmGuiApp
{
    private readonly    BasicGuiView    localView;
    private readonly    DemoResources   resources;

    public BasicGuiApp(SmGuiBackend backend) : base(backend)
    {
        resources   = new DemoResources(backend);
        // assign view factory for remote session
        ViewFactory = session => new BasicGuiView(resources, session);
        localView   = new BasicGuiView(resources, SessionLoop.CreateLocalSession());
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
