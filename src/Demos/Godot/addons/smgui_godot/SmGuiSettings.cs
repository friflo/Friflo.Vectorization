using Godot;

// ReSharper disable InconsistentNaming
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable RedundantIfElseBlock
// ReSharper disable ReplaceWithFieldKeyword
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


/// <summary>
/// Provide access to a shared <see cref="GodotGuiBackend"/>.<br/>
/// A single <see cref="SmGuiSettings"/> must be created for every Godot project.
/// </summary>
/// <remarks>
/// 1. Create a Script <c>SmGuiAutoload</c>
/// <code>
///     public partial class SmGuiAutoload : SmGuiSettings;
/// </code>
/// 2. Add this class to: Project > Project Settings ... > Global > Select Script
/// </remarks>
public partial class SmGuiSettings : Node
{
    /// <summary> Is disposed on <see cref="Node.NotificationWMCloseRequest"/></summary>
    protected                       GodotGuiPipeline?   GuiPipeline { get; set; }
    public static readonly          IGuiAssets          DefaultGuiAssets = new DefaultGuiAssets();    
    
    private static SmGuiSettings?   Singleton;
    
    protected SmGuiSettings() {
        Singleton = this;
    }
    
    private const string Msg = "SmGuiSettings not initialized. See: SmGuiSettings";

    internal static GodotGuiPipeline GetPipeline()
    {
        var shared = Singleton ??= new SmGuiSettings(); //  throw new InvalidOperationException(Msg);
        return shared.GuiPipeline ??= new GodotGuiPipeline();
    }
    
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) {
            ShutdownBackend();
        }
    }

    public override void _ExitTree() {
        ShutdownBackend();
    }
    
    protected void ShutdownBackend()
    {
        GuiPipeline?.Dispose();
        GuiPipeline = null;
    }
}