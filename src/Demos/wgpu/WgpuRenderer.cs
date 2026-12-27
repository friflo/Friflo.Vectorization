using Friflo.SmGui;
using Friflo.SmGui.WGPU;
using Friflo.WGPU.SDL3;

// ReSharper disable ConvertToPrimaryConstructor
namespace Friflo.WGPU;

/// <summary>
/// Default WGPU renderer for <see cref="SmGuiApp"/> instances.
/// You can copy and paste this class to customize the rendering pipeline or clear behavior.
/// </summary>
public sealed class WgpuRenderer : IWgpuRenderer
{
    public              SmGuiBackend            GuiBackend  => wgpuBackend;
    private             AppHost?                host;
    
    private readonly    WgpuGuiBackend          wgpuBackend;
    private             WgpuBatch?              batch;
    private readonly    GpuRenderPassDescriptor renderPassDescriptor    = new () { colorAttachments = [ default ] };
    private readonly    PerfLog                 perfLog                 = new();
    private readonly    TextureFormat           swapChainFormat;
    

    public void OnShutdown()
    {
        host?.Shutdown();
        host = null;
        batch?.Dispose();
    }
    
    public WgpuRenderer(WgpuHost wgpuHost)
    {
        wgpuBackend = new WgpuGuiBackend(wgpuHost.Device, new DefaultGuiAssets()) {
            RuntimeEventHandler = Sdl3EventHandler.Instance
        };
        swapChainFormat = wgpuHost.SwapChainFormat;
    }
    
    public AppHost CreateGuiApp(CreateGuiApp createGui) {
        host    = createGui(GuiBackend);
        batch   = wgpuBackend.CreateBatch(host.GuiHost, swapChainFormat);
        return host;
    }
    
    public void OnWindowChanged(int width, int height)
    {
        var color = host?.ClearValue ?? 0x999C9EFF;
        renderPassDescriptor.colorAttachments[0] = new GpuRenderPassColorAttachment {
            loadOp      = LoadOp.Clear,
            storeOp     = StoreOp.Store,
            clearValue  = color.AsGpuColor()
        };
    }
    
    public void OnFrame(in RenderTarget target)
    {
        using var stats = new FrameStatsScope(batch);
        perfLog.Trace(10000);
        
        if (batch == null) {
            return;
        }
        host?.RenderApp(batch, target.Width, target.Height);

        batch.DrawCommandList(target, renderPassDescriptor);
    }
}
