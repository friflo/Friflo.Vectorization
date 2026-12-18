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
/// A single <see cref="SharedBackend"/> must be created for every Godot project.
/// </summary>
/// <remarks>
/// 1. Create a Script <c>SmGuiAutoload</c>
/// <code>
///     public partial class SmGuiAutoload : SharedBackend
///     {
///         public override void _EnterTree() {
///             PlayerInstance?.Dispose();
///             PlayerInstance = new GodotGuiBackend(new DefaultGuiAssets());
///         }
///     }
/// </code>
/// 2. Add this class to: Project > Project Settings ... > Global > Select Script
/// </remarks>
public partial class SharedBackend : Node
{
    protected           static GodotGuiBackend? PlayerInstance;
    protected internal  static GodotGuiBackend? EditorInstance; // is disposed by EditorPlugin
    
    private const string Msg = "SharedBackend.Instance not initialized. See: SharedBackend";
    
    public static GodotGuiBackend Instance
    {
        get {
            if (Engine.IsEditorHint()) {
                return EditorInstance ??= new GodotGuiBackend(new DefaultGuiAssets());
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