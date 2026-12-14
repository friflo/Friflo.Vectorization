using Friflo.SmGui;

namespace Demos.HelloWorld;


public sealed class HelloGuiApp : SmGuiApp
{
    private  readonly   HelloGuiView    localView;
    /// shared by all sessions - plain field, no lock: all sessions run on the loop thread.
    internal            float           sharedSlider = 50;

    public HelloGuiApp(SmGuiBackend backend) : base(backend)
    {
        // assign view factory for remote sessions
        ViewFactory = session => new HelloGuiView(this, session);
        localView   = new HelloGuiView(this, SessionLoop.CreateLocalSession());
    }
    
    public override void RenderApp(SmBatch batch,  int width, int height)
    {
        SessionLoop.IterateSessions();
        localView.RenderView(batch, width, height);
    }
}
