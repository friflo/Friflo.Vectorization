using Friflo.SmGui;

namespace Demos.BasicGui;


public sealed class BasicGuiApp : SmGuiApp
{
    private readonly    BasicGuiView    view;
    private readonly    DemoResources   resources;

    public BasicGuiApp(SmGuiBackend backend) : base(backend)
    {
        resources   = new DemoResources(backend);
        // assign view factory for remote session
        ViewFactory = session => new BasicGuiView(resources, session);
        view        = new BasicGuiView(resources, SessionLoop.CreateLocalSession());
    }

    public override void Dispose()
    {
        SessionLoop.Dispose();
        resources.Dispose();
        base.Dispose();
    }
    
    public override void RenderApp(SmBatch batch,  int width, int height)
    {
        SessionLoop.IterateSessions();
        view.RenderGui(batch, width, height);
    }
}
