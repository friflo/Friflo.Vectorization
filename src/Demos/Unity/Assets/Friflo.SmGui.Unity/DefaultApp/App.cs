

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;

internal sealed class DefaultGuiApp : SmGuiApp
{
    private  readonly   DefaultGuiView    localView;
    /// shared by all sessions - plain field, no lock: all sessions run on the loop thread.
    internal            float           sharedSlider = 50;

    internal DefaultGuiApp(SmGuiBackend backend) : base(backend)
    {
        // assign view factory for remote sessions
        ViewFactory = session => new DefaultGuiView(this, session);
        localView   = new DefaultGuiView(this, SessionLoop.CreateLocalSession());
    }
    
    public override void RenderApp(SmBatch batch, int width, int height)
    {
        SessionLoop.IterateSessions();
        localView.RenderView(batch, width, height);
    }
}
