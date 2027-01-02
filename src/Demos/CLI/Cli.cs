using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Friflo.SmGui;
using Friflo.SmGui.Headless;
using Friflo.SmGui.Session;

// ReSharper disable ClassWithVirtualMembersNeverInherited.Global
namespace CLI;


/// <summary>
/// Minimal CLI implementation supporting remote browser sessions.<br/>
/// Copy this class to customize it, or subclass it and override <see cref="ExecuteCommandAsync"/>.
/// </summary>
public class Cli
{
    private readonly        CpuBackend      guiBackend;
    private readonly        SmGuiApp        app;
    private readonly        LocalHost       localHost = new();
    private readonly        SmSessionLoop   loop;
    private static readonly TextWriter      Cout = Console.Out;

    public Cli(string title, CreateGuiApp createGuiApp)
    {
        guiBackend  = new CpuBackend("CLI", new DefaultGuiAssets());
        app         = createGuiApp(new GuiContext(guiBackend, localHost));
        loop        = app.SessionLoop;
        Cout.WriteLine($"{title} started");
        Cout.WriteLine($"Web:    {loop.Config.WebApp}");
        Cout.WriteLine($"WebRTC: {loop.Config.WebRtcApp}");
    }
    
    public void Shutdown()
    {
        localHost.Shutdown(app, null);
        guiBackend.Dispose();
    }

    public void Run() {
        Help();
        var runner = new LoopRunner(loop);
        _ = Task.Run(() => ReadConsoleLoopAsync(runner));
        runner.Run();
    }
    
    private bool running = true;
    
    private async Task ReadConsoleLoopAsync(LoopRunner runner)
    {
        while (running) {
            await ThreadPoolAwaiter.SwitchToAsync();    // ensure running on ThreadPool worker thread
            await Cout.WriteAsync(">");                 // <- running on worker thread here
            var cmd = await Console.In.ReadLineAsync();
            
            await loop.DispatchAsync();                 // continue execution on loop thread to avoid explicit locks and contention
            await ExecuteCommandAsync(cmd);             // <- now running on main (loop) thread here
        }
        await Cout.WriteLineAsync($"exiting");
        runner.Shutdown();
    }
    
    // ----------------------------- commands ----------------------------- 
    protected virtual async Task ExecuteCommandAsync(string? cmd)
    {
        switch (cmd) {
            case null:
            case "exit":    Exit();                 return;
            case "":                                return;
            case "help":    Help();                 return;
            case "delay":   await DelayExample();   return;
            default:        InvalidCmd(cmd);        return;
        }
    }
    
    protected virtual void Exit() {
        running = false;
    }
    
    protected virtual void Help() {
        Cout.WriteLine("commands: exit, help, delay");
    }
    
    private static void InvalidCmd(string? cmd) {
        Cout.WriteLine($"invalid cmd: {cmd}");
    }
    
    private static async Task DelayExample()
    {
        await Cout.WriteAsync($"delay (5 sec) - browser sessions stay responsive ... ");
        // avoid blocking loop thread - browser sessions stay responsive. Run IO heavy operations on worker thread
        await Task.Run(() => Thread.Sleep(5000)); // Sleep does not block main thread
        await Cout.WriteLineAsync($"finished");
    }
}

