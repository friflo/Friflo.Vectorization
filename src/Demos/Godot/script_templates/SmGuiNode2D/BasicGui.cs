using Godot;
using System;
using Friflo.SmGui;
using Friflo.SmGui.Godot;
using Friflo.SmGui.WebRTC;
using SmGui;


[Tool] [Icon("res://addons/smgui_godot/icons/friflo.svg")]
public partial class _CLASS_ : SmGuiNode2D
{
	private SmSignalingClient? client;
		
	public override void _Ready()
	{
		var config = new AppConfig();
		client = IsPlayer ? SmSignalingClient.Connect(config, new Uri("https://smgui.runasp.net/?app=godot-app"), AppIdType.Auto) : null;
		var backend = CreateBackend(new DefaultGuiAssets());
		App = new _CLASS_App(backend).WithSessions(config);
	}
	
	public override void _ExitTree()
	{
		base._ExitTree();
		client?.Close();
		client = null;
	}
}
