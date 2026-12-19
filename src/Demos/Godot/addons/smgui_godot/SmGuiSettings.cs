using System;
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
    internal static SmGuiSettings? Singleton;
    private  static SmGuiSettings  GetSingleton() => Singleton ??= new SmGuiSettings(); //  throw new InvalidOperationException(Msg);

    /// <summary> Is disposed on <see cref="Node.NotificationWMCloseRequest"/></summary>
    protected GodotGuiBackend?    PlayerBackend { get; set => field = SetClientActions(value); }
    
    /// <summary> Is disposed by <see cref="SmGuiPlugin"/> </summary>
    protected internal GodotGuiBackend?    EditorBackend { get; set => field = SetClientActions(value); }

    protected SmGuiSettings() {
        Singleton = this;
    }
    
    private const string Msg = "SmGuiSettings not initialized. See: SmGuiSettings";
    
    private GodotGuiBackend? SetClientActions(GodotGuiBackend? value) {
        value?.SetClientActions(new GodotClientAction(this));
        return value;
    }
    
    public static GodotGuiBackend Instance
    {
        get {
            var shared = GetSingleton();
            if (Engine.IsEditorHint()) {
                return shared.EditorBackend ??= new GodotGuiBackend(new DefaultGuiAssets());
            } else {
                return shared.PlayerBackend ??= new GodotGuiBackend(new DefaultGuiAssets());
            }
        }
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
        PlayerBackend?.Dispose();
        PlayerBackend = null;
        // EditorBackend?.Dispose();
        // EditorBackend = null;
    }
}