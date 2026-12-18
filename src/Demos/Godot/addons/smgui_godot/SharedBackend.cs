using System;
using Godot;

// ReSharper disable InconsistentNaming
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable RedundantIfElseBlock
// ReSharper disable ReplaceWithFieldKeyword
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


/// <summary>
/// Provide access to a shared <see cref="GodotOffscreenGuiBackend"/>.<br/>
/// A single <see cref="SharedBackend"/> must be created for every Godot project.
/// </summary>
/// <remarks>
/// 1. Create a Script <c>SmGuiAutoload</c>
/// <code>
///     public partial class SmGuiAutoload : SharedBackend
///     {
///         public override void _EnterTree() {
///             PlayerInstance?.Dispose();
///             PlayerInstance = new GodotOffscreenGuiBackend(new DefaultGuiAssets());
///         }
///     }
/// </code>
/// 2. Add this class to: Project > Project Settings ... > Global > Select Script
/// </remarks>
public partial class SharedBackend : Node
{
    protected           static GodotOffscreenGuiBackend? PlayerInstance;
    protected internal  static GodotOffscreenGuiBackend? EditorInstance; // is disposed by EditorPlugin
    
    private const string Msg = "SharedBackend.Instance not initialized. See: SharedBackend";
    
    public static GodotOffscreenGuiBackend Instance
    {
        get {
            if (Engine.IsEditorHint()) {
                return EditorInstance ??= new GodotOffscreenGuiBackend(new DefaultGuiAssets());
            } else {
                return PlayerInstance ?? throw new InvalidOperationException(Msg);
            }
        }
    }
    
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) {
            Shutdown();
        }
    }

    public override void _ExitTree() {
        Shutdown();
    }
    
    protected static void Shutdown()
    {
        PlayerInstance?.Dispose();
        PlayerInstance = null;
    }
}