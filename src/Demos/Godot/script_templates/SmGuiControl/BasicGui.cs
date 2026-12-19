// This template is not used. CreateGuiScripts.OnScriptCreated() generates the script
using Godot;
using System;
using Friflo.SmGui;
using Friflo.SmGui.Godot;
using Friflo.SmGui.WebRTC;
using SmGui;


[Tool] [Icon("res://addons/smgui_godot/icons/friflo.svg")]
public partial class _CLASS_ : SmGuiControl
{
	private SmSignalingClient? client;
		
	public _CLASS_()
	{
		var config = new AppConfig();
		client = IsPlayer ? SmSignalingClient.Connect(config, new Uri("https://smgui.runasp.net/?app=godot-app"), AppIdType.Auto) : null;
		App = new _CLASS_App(Backend).WithSessions(config);
	}
	
	protected override void Dispose(bool disposing)
	{
		if (disposing) {
			client?.Close();
			client = null;
		}
		base.Dispose(disposing);
	}
}
