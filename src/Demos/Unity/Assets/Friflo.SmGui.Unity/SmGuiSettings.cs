// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


namespace Friflo.SmGui.Unity;


public partial class SmGuiSettings
{
    /// <summary> Is disposed on <see cref="Node.NotificationWMCloseRequest"/></summary>
    protected                       UnityGuiPipeline?   GuiPipeline { get; set; }
    public static readonly          IGuiAssets          DefaultGuiAssets = new DefaultGuiAssets();    
    
    private static SmGuiSettings?   Singleton;
    
    protected SmGuiSettings() {
        Singleton = this;
    }
    
    private const string Msg = "SmGuiSettings not initialized. See: SmGuiSettings";

    internal static UnityGuiPipeline GetPipeline()
    {
        var shared = Singleton ??= new SmGuiSettings(); //  throw new InvalidOperationException(Msg);
        return shared.GuiPipeline ??= new UnityGuiPipeline(null);
    }
    
    /*
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) {
            ShutdownBackend();
        }
    }

    public override void _ExitTree() {
        ShutdownBackend();
    } */
    
    protected void ShutdownBackend()
    {
        GuiPipeline?.Dispose();
        GuiPipeline = null;
    }
}