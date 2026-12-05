using Friflo.SmGui;

namespace Demos.HelloWorld;


public sealed class HelloGuiApp : SmGuiApp
{
    private  readonly   HelloGuiView    view;
    private  readonly   DemoResources   resources;
    /// shared by all sessions - plain field, no lock: all sessions run on the loop thread.
    internal            float           sharedSlider = 50;

    public HelloGuiApp(SmGuiBackend backend) : base(backend)
    {
        resources   = new DemoResources(backend);
        // assign view factory for remote session
        ViewFactory = session => new HelloGuiView(this, session);
        view        = new HelloGuiView(this, SessionLoop.CreateLocalSession());
    }

    public override void Dispose()
    {
        SessionLoop.Dispose();
        resources.Dispose();
    }
    
    public override void RenderApp(SmBatch batch,  int width, int height)
    {
        SessionLoop.IterateSessions();
        view.RenderView(batch, width, height);
    }
}
