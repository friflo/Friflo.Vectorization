#if TOOLS

using Godot;
using Friflo.SmGui.Godot.Plugin;

[Tool]
public partial class SmGuiPlugin : EditorPlugin
{
	private readonly CreateGuiScripts createGuiScripts = new();

	public override void _EnterTree()
	{
		createGuiScripts.EnterTree();
	}

	public override void _ExitTree()
	{
		createGuiScripts.ExitTree();
	}
}
#endif
