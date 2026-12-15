using Demos.BasicGui;
using Friflo.SmGui;
using Friflo.SmGui.Godot;
using Godot;

namespace TestGodot;

[Tool]
[GlobalClass]
public partial class SmGuiNode2D : SmGuiOffscreen2D
{
    public override void _Ready() {
        var backend = CreateBackend(new DefaultGuiAssets());
        App = new BasicGuiApp(backend);
    }
}