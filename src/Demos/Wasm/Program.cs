using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using Demos;
using Demos.BasicGui;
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
    private static async Task Main(string[] _)
    {
        var cpuBackend  = new CpuBackend("Wasm", new DefaultGuiAssets()) {
            Runtime             = new WasmRuntime(),
            RuntimeEventHandler = WasmRuntimeEventHandler.Instance
        };
        var resources = new DemoResources(cpuBackend);

        // Create one session loop per App
        var loop = new SmSessionLoop(cpuBackend) {
            ViewFactory = session => new BasicGuiView(resources, session)
        };
        
        var config = new AppConfig(loop);
        await SmSignalingClient.ConnectAsync(config, new Uri(SignalingServer.Url), AppIdType.Auto);
        
        JSHost.GlobalThis.SetProperty("onAppStarted", loop.Config.AppId);
    }
}