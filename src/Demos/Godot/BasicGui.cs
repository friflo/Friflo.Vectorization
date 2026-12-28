using Godot;
using System;
using Demos.BasicGui;
using Friflo.SmGui;
using Friflo.SmGui.Godot;
using Friflo.SmGui.WebRTC;

[Tool]
public partial class BasicGui : SmGuiControl
{
	private SmSignalingClient? client;
	
	public BasicGui() {
		var config = new AppConfig();
		client = IsPlayer ? SmSignalingClient.Connect(config, new Uri(SignalingServer.Url), AppIdType.Auto) : null;
		App = new BasicGuiApp(new GuiContext(Backend, localHost)).WithSessions(config);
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
