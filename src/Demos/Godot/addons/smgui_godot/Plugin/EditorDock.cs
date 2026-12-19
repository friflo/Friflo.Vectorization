// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if TOOLS

using Godot;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot.Plugin;

internal class SmGuiEditorDock
{
#if GODOT4_6_OR_GREATER
    private EditorDock? dock;

    internal void CreateEditorDock(EditorPlugin plugin, EditorDock.DockSlot slot)
    {
        var dockScene   = GD.Load<PackedScene>("res://addons/smgui_godot/smgui_dock.tscn");
        var dockContent = dockScene.Instantiate<Control>();

        // Wrap the control in an EditorDock and register it with the editor.
        dock                = new EditorDock();
        dock.Title          = "SmGui";
        dock.DefaultSlot    = slot;
        dock.AddChild(dockContent);
        plugin.AddDock(dock);
    }
	
    internal void RemoveEditorDock(EditorPlugin plugin)
    {
        // Remove the dock and free its node tree on plugin unload.
        if (dock != null)
        {
	        plugin.RemoveDock(dock);
            dock.QueueFree();
            dock = null;
        }
    }
#else
	private Control? dock;
	
	internal void CreateEditorDock(EditorPlugin plugin, EditorPlugin.DockSlot slot)
	{
		// Load the dock scene and register its root Control directly.
		var dockScene   = GD.Load<PackedScene>("res://addons/smgui_godot/smgui_dock.tscn");
		dock            = dockScene.Instantiate<Control>();
		dock.Name       = "SmGui";
		plugin.AddControlToDock(slot, dock);
	}
	
	internal void RemoveEditorDock(EditorPlugin plugin)
	{
		// Remove the dock control and free it on plugin unload.
		if (dock != null)
		{
			plugin.RemoveControlFromDocks(dock);
			dock.QueueFree();
			dock = null;
		}
	}
#endif
}

#endif