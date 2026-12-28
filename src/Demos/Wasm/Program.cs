using System;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Demos.BasicDraw;
using Demos.BasicGui;
using Demos.HelloWorld;
using Friflo.SmGui;
using Friflo.SmGui.Headless;
using Friflo.SmGui.WebRTC;

// requires one-time activation of developer certificate:
//   dotnet dev-certs https --trust

// ReSharper disable RedundantCaseLabel
[SupportedOSPlatform("browser")]
internal static class Program
{
    // called from JS via:  await runtime.runMain();
    private static async Task Main(string[] args)
    {
        var demo = args.Length > 0 ? args[0] : "BasicGui";
        var localHost = new LocalHost {
            Runtime             = new WasmRuntime(),
            RuntimeEventHandler = WasmRuntimeEventHandler.Instance
        };
        var backend = new CpuBackend("Wasm", new DefaultGuiAssets());
        var app     = CreatApp(demo, new GuiContext(backend, localHost));
        var loop    = app.SessionLoop;
        
        var config = new AppConfig(loop);
        await SmSignalingClient.ConnectAsync(config, new Uri($"https://smgui.runasp.net/?app={demo}"), AppIdType.Auto);
        
        JSHost.GlobalThis.SetProperty("onAppStarted", loop.Config.AppId);
        loop.SessionsChanged += _ =>  JSHost.GlobalThis.SetProperty("onSessionsChanged", loop.SessionCount);
    }
    
    private static SmGuiApp CreatApp(string demo, GuiContext cx)
    {
        switch (demo) {
            default:
            case "HelloWorld":  return new HelloGuiApp(cx);
            case "BasicDraw":   return new BasicDrawApp(cx);
            case "BasicGui":    return new BasicGuiApp(cx);
        }
    }
}