using System;
using Demos.BasicGui;
using Friflo.SmGui;
using Friflo.SmGui.Godot;
using Friflo.SmGui.WebRTC;
using Godot;

namespace TestGodot;

[Tool]
[GlobalClass]
public partial class SmGuiNode2D : SmGuiOffscreen2D
{
    private SmSignalingClient? client;
        
    public override void _Ready()
    {
        var config = new AppConfig();
        client = IsPlayer ? SmSignalingClient.Connect(config, new Uri(SignalingServer.Url), AppIdType.Auto) : null;
        var backend = CreateBackend(new DefaultGuiAssets());
        App = new BasicGuiApp(backend).WithSessions(config);
    }
    
    public override void _ExitTree()
    {
        base._ExitTree();
        client?.Close();
        client = null;
    }
}