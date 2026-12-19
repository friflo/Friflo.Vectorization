using Friflo.SmGui;
using Godot;
using Friflo.SmGui.Godot;

public partial class DockPanel : PanelContainer
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		var control = (SmGuiControl)FindChild("SmGui");
		control.Backend = new GodotGuiBackend(new DefaultGuiAssets(), SmGuiPlugin.editorPipeline!);
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
