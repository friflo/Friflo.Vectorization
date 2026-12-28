

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;

public sealed class DefaultGuiApp : SmGuiApp
{
    private  readonly   DefaultGuiView    localView;

    public DefaultGuiApp(GuiContext context) : base(context)
    {
        // assign view factory for remote sessions
        ViewFactory = session => new DefaultGuiView(this, session);
        localView   = new DefaultGuiView(this, CreateLocalSession());
    }
    
    public override void RenderApp(SmBatch batch, int width, int height)
    {
        SessionLoop.IterateSessions();
        localView.RenderView(batch, width, height);
    }
}
