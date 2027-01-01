


using System;
using Friflo.SmGui;
using Friflo.SmGui.SDL3GPU;

// ReSharper disable once CheckNamespace
namespace SDL3;


public class Sdl3Game : Sdl3GpuWindow
{
    private readonly    Sdl3GpuGui  gui;
    private readonly    string      title;
    private             nint        gpuDevice;
    
    public Sdl3Game(string title, int width, int height, CreateGuiApp createGuiApp)
    {
        this.title = title;
        CreateWindow(title, width, height);
        gui = new Sdl3GpuGui(createGuiApp) { ClientAction = new Sdl3ClientAction(Window) };
    }
    
    protected override SDL.AppResult OnInit()
    {
        SetSdlWindowIcon();

        SDL.ShowWindow(Window);
        
        var format = SDL.GPUShaderFormat.SPIRV | SDL.GPUShaderFormat.DXIL | SDL.GPUShaderFormat.MetalLib;
        // format = SDL.GPUShaderFormat.SPIRV; // check Vulkan on Windows
        const bool debugMode = false; // true decrease perf by 50%
        
        gpuDevice = SDL.CreateGPUDevice(format, debugMode, null);
        gui.Initialize(gpuDevice, Window, new DefaultGuiAssets());
        
        var driver = SDL.GetGPUDeviceDriver(gpuDevice);
         SDL.SetWindowTitle(Window, $"{title} - {driver}");
        
        return base.OnInit();
    }
    
    protected override SDL.AppResult OnIterate()
    {
        var cmdBuf = SDL.AcquireGPUCommandBuffer(gpuDevice);
        if (cmdBuf == IntPtr.Zero) {
            return SDL.AppResult.Continue;
        }
        
        // Acquires swapchain texture and waits if GPU is behind;
        if (!SDL.WaitAndAcquireGPUSwapchainTexture(cmdBuf, Window, out var swapchainTexture, out var width, out var height)
            || swapchainTexture == IntPtr.Zero
            || width == 0 || height == 0)
        {
            SDL.SubmitGPUCommandBuffer(cmdBuf);
            return SDL.AppResult.Continue;
        }

        var clearValue  = gui.App?.ClearValue ?? Color32.Gray;
        var colorTarget = new SDL.GPUColorTargetInfo {
            Texture     = swapchainTexture,
            ClearColor  = clearValue.AsGpuColor(),
            LoadOp      = SDL.GPULoadOp.Clear,
            StoreOp     = SDL.GPUStoreOp.Store
        };
        gui.Draw(cmdBuf, colorTarget, (int)width, (int)height);

        SDL.SubmitGPUCommandBuffer(cmdBuf);

        return SDL.AppResult.Continue;
    }
    
    protected override SDL.AppResult OnEvent(in SDL.Event ev)
    {
        gui.HandleEvent(ev);
        return base.OnEvent(ev);
    }
    
    protected override void OnQuit()
    {
        gui.Dispose();
        SDL.ReleaseWindowFromGPUDevice(gpuDevice, Window);
        SDL.DestroyGPUDevice(gpuDevice);
        gpuDevice = IntPtr.Zero;
        
        base.OnQuit();
    }
}