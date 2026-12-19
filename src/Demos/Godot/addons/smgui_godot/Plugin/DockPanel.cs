// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if TOOLS

using Godot;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot.Plugin;

public partial class DockPanel : PanelContainer
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		var control = (SmGuiControl)FindChild("SmGui");
		var backend = new GodotGuiBackend(SmGuiSettings.DefaultGuiAssets, SmGuiPlugin.editorPipeline!);
		backend.SetClientActions(new GodotClientAction(this));
		control.Backend = backend; 
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}

#endif
