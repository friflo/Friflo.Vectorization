#if TOOLS
using Godot;
using System;
using Friflo.SmGui.Godot;

[Tool]
public partial class SmGuiPlugin : EditorPlugin
{
	public override void _EnterTree()
	{
		var xxx = new SmGuiOffscreen2D();
		// Initialization of the plugin goes here.
	}

	public override void _ExitTree()
	{
		// Clean-up of the plugin goes here.
	}
}
#endif
