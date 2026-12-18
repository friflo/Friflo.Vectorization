using Friflo.SmGui;
using Friflo.SmGui.Godot;

namespace TestGodot;

public partial class SmGuiAutoload : SharedBackend
{
    public override void _EnterTree() {
        PlayerInstance?.Dispose();
        PlayerInstance = new GodotOffscreenGuiBackend(new DefaultGuiAssets());
    }
}