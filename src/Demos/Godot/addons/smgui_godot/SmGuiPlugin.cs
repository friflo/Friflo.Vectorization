// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if TOOLS

using Godot;
using Friflo.SmGui.Godot.Plugin;

// ReSharper disable InconsistentNaming
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;

[Tool]
internal partial class SmGuiPlugin : EditorPlugin
{
	private readonly	CreateGuiScripts	createGuiScripts	= new();
	private readonly	SmGuiDock			dock				= new();
	private				ScriptCreateDialog?	scriptCreateDialog;
	private				Callable			onScriptCreatedCallable;
	internal static		GodotGuiBackend?    editorBackend;

	private SmGuiPlugin() {
		editorBackend = new GodotGuiBackend(new DefaultGuiAssets());
		editorBackend.SetClientActions(new GodotClientAction(this));
	}

	public override void _EnterTree()
	{
		AddCreateGuiScripts();
#if GODOT4_6_OR_GREATER
		dock.CreateEditorDock(this, EditorDock.DockSlot.LeftUr);
#else
		dock.CreateEditorDock(this, DockSlot.LeftUr);
#endif
	}

	public override void _ExitTree()
	{
		RemoveCreateGuiScripts();
		dock.RemoveEditorDock(this);
		editorBackend?.Dispose();
		editorBackend = null;
	}
	
	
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
