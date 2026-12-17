#if TOOLS

using Godot;
using Friflo.SmGui.Godot.Plugin;

[Tool]
internal partial class SmGuiPlugin : EditorPlugin
{
	private readonly	CreateGuiScripts	createGuiScripts = new();
	private				ScriptCreateDialog?	scriptCreateDialog;
	private				Callable			onScriptCreatedCallable;

	public override void _EnterTree()
	{
		AddCreateGuiScripts();
		CreateEditorDock();
	}

	public override void _ExitTree()
	{
		RemoveCreateGuiScripts();
		RemoveEditorDock();
	}
	
#region --- Create SmGui Editor Dock ---

#if false && GODOT4_6_OR_GREATER
	private EditorDock? dock;

	private void CreateEditorDock() {
		var dockScene   = GD.Load<PackedScene>("res://addons/smgui_godot/smgui_editor.tscn");
		var dockContent = dockScene.Instantiate<Control>();

		// Wrap the control in an EditorDock and register it with the editor.
		dock                = new EditorDock();
		dock.Title          = "SmGui";
		dock.DefaultSlot    = EditorDock.DockSlot.LeftUl;
		dock.AddChild(dockContent);
		AddDock(dock);
	}
	
	private void RemoveEditorDock() {
		// Remove the dock and free its node tree on plugin unload.
		if (dock != null)
		{
			RemoveDock(dock);
			dock.QueueFree();
			dock = null;
		}
	}
#else
	private Control? dock;
	
	private void CreateEditorDock() {
		// Load the dock scene and register its root Control directly.
		var dockScene   = GD.Load<PackedScene>("res://addons/smgui_godot/smgui_editor.tscn");
		dock            = dockScene.Instantiate<Control>();
		dock.Name       = "SmGui";
		AddControlToDock(DockSlot.LeftUl, dock);
	}
	
	private void RemoveEditorDock() {
		// Remove the dock control and free it on plugin unload.
		if (dock != null)
		{
			RemoveControlFromDocks(dock);
			dock.QueueFree();
			dock = null;
		}
	}
#endif


#endregion
	
#region --- Create SmGui scripts via Plugin ---
	private void AddCreateGuiScripts() {
		// Connect to ScriptCreateDialog to scaffold companion files when a script is created.
		onScriptCreatedCallable = new Callable(createGuiScripts, CreateGuiScripts.MethodName.OnScriptCreated); //
		scriptCreateDialog = FindScriptCreateDialog(EditorInterface.Singleton.GetBaseControl());
		if (scriptCreateDialog != null && !scriptCreateDialog.IsConnected(ScriptCreateDialog.SignalName.ScriptCreated, onScriptCreatedCallable))
		{
			scriptCreateDialog.Connect(ScriptCreateDialog.SignalName.ScriptCreated, onScriptCreatedCallable);
		}
	}
	
	private void RemoveCreateGuiScripts() {
		if (scriptCreateDialog != null && IsInstanceValid(scriptCreateDialog)
		                               && onScriptCreatedCallable.Target != null
		                               && scriptCreateDialog.IsConnected(ScriptCreateDialog.SignalName.ScriptCreated, onScriptCreatedCallable))
		{
			scriptCreateDialog.Disconnect(ScriptCreateDialog.SignalName.ScriptCreated, onScriptCreatedCallable);
		}
		scriptCreateDialog = null;
	}

	private static ScriptCreateDialog? FindScriptCreateDialog(Node? root)
	{
		if (root == null) {
			return null;
		}
		if (root is ScriptCreateDialog dialog) {
			return dialog;
		}
		foreach (var child in root.GetChildren())
		{
			var found = FindScriptCreateDialog(child);
			if (found != null)
				return found;
		}
		return null;
	}
#endregion
}
#endif
