using System.Numerics;
using Friflo.SmGui;
using Friflo.SmGui.Http;
using Friflo.SmGui.TUI;

// ReSharper disable ConvertToPrimaryConstructor
namespace SmGui.SignalingServer;


/// <summary> Each session has its own <see cref="GuiView"/> instance. </summary>
public class SignalingView : GuiView
{
    private readonly    SmSignaling         signaling;
    private readonly    List<SmSignalApp>   apps    = [];
    private readonly    List<SmSignalPeer>  clients = [];
    private readonly    FramePerf           perf;
    
    public SignalingView(SmSignaling signaling, ViewSession session) : base(session)
    {
        this.signaling = signaling;
        perf = new FramePerf(true);
        session.Action.SetWindowTitle("Signaling Server");
    }
    
    public override void RenderView(SmBatch batch, int width, int height)
    {
        var gui = batch.BeginGui(width, height);
        using (gui.BeginWindow("WebRTC apps", new Vector2(50, 50),  new Vector2(600, 400), traits: 0, TuiBorder.Rounded)) { // (500, 450) (1000, 850)
            Apps(gui);
        }
        using (gui.BeginWindow("Web clients", new Vector2(700, 50), new Vector2(600, 400), traits: 0, TuiBorder.Rounded)) { // (500, 450) (1000, 850)
            Clients(gui);
        }
        using (gui.BeginWindow("Project Info", new Vector2(50, 500), new Vector2(600, 250), traits: 0, TuiBorder.Rounded)) {
            ProjectInfo(gui);
        }
        using (gui.BeginWindow("Performance", new(1350, 50), new(400, 800))) {
            perf.Render(gui);
        }
    }
    
    private void Apps(Gui gui)
    {
        apps.Clear();
        apps.AddRange(signaling.Apps);
        apps.Sort((app1, app2) => -app1.registered.CompareTo(app2.registered));
        gui.Label("registered apps", Color32.Teal);
        gui.Spacer();
        
        foreach (var guiApp in apps)
        {
            using (gui.BeginHorizontal()) {
                if (gui.Button(guiApp.name)) {
                    gui.Action.OpenUrl(guiApp.url, guiApp.name);
                }
                if (guiApp.Online) {
                    gui.Label("sessions: ");
                    var sb = gui.widget.StringBuilder().Append(guiApp.SessionCount);
                    gui.Label(sb.Span());
                } else {
                    gui.Label("offline");
                }
            }
        }
    }
    
    private void Clients(Gui gui)
    {
        clients.Clear();
        clients.AddRange(signaling.Clients);
        clients.Sort((c1, c2) => c1.registered.CompareTo(c2.registered));
        gui.Label("connecting clients", Color32.Teal); // WebRTC uses term: "negotiation"
        gui.Spacer();
        
        foreach (var client in clients)
        {
            gui.Label(client.connection);
        }
    }
    
    private static void ProjectInfo(Gui gui)
    {
        using (gui.BeginHorizontal()) {
            gui.Label("Source");
            if (gui.Button("GitHub")) {
                gui.Action.OpenUrl("https://github.com/friflo/Friflo.Vectorization/tree/main/src/Demos/Wasm");
            }
        }
        using (gui.BeginHorizontal()) {
            gui.Label("Demo");
            if (gui.Button("github.io")) {
                gui.Action.OpenUrl("https://friflo.github.io/Friflo.Vectorization/demo.html");
            }
        }
    }
}