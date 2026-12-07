using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using Demos;
using Demos.BasicDraw;
using Demos.BasicGui;
using Demos.HelloWorld;
using Friflo.SmGui;
using Friflo.SmGui.Headless;
using Friflo.SmGui.Session;
using Friflo.SmGui.WebRTC;


// requires one-time activation of developer certificate:
//   dotnet dev-certs https --trust

[SupportedOSPlatform("browser")]
internal static class Program
{
    // called from JS via:  await runtime.runMain();
    private static async Task Main(string[] args)
    {
        var demo = args.Length > 0 ? args[0] : "BasicGui";
        var cpuBackend  = new CpuBackend("Wasm", new DefaultGuiAssets()) {
            Runtime             = new WasmRuntime(),
            RuntimeEventHandler = WasmRuntimeEventHandler.Instance
        };
        var resources = new DemoResources(cpuBackend);

        // Create one session loop per App
        var loop = new SmSessionLoop(cpuBackend) {
            ViewFactory = session => CreateView(demo, session, resources)
        };
        
        var config = new AppConfig(loop);
        await SmSignalingClient.ConnectAsync(config, new Uri(SignalingServer.Url), AppIdType.Auto);
        
        JSHost.GlobalThis.SetProperty("onAppStarted", loop.Config.AppId);
    }
    
    private static GuiView CreateView(string demo, ViewSession session, DemoResources resources)
    {
        switch (demo) {
            case "BasicDraw":   return new BasicDrawView(resources, session);
            case "BasicGui":
            default:            return new BasicGuiView(resources, session);
        };
    }
}