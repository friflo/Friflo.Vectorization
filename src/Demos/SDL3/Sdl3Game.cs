using System;
using Friflo.SmGui;
using Friflo.SmGui.SDL3GPU;

// ReSharper disable once CheckNamespace
namespace SDL3;


// backend:  https://github.com/edwardgushchin/SDL3-CS
/// <summary>
/// Minimal SDL3 implementation using SDL3 GPU.<br/>
/// You can copy this class for customization or for using SDL3-specific APIs.
/// </summary>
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
        const bool debugMode = false; // false improves performance by ~50%
        gpuDevice = SDL.CreateGPUDevice(format, debugMode, null);
        if (gpuDevice == 0) throw new InvalidOperationException($"CreateGPUDevice failed: {SDL.GetError()}");
        
        if (!SDL.ClaimWindowForGPUDevice(gpuDevice, Window)) throw new InvalidOperationException($"ClaimWindowForGPUDevice failed: {SDL.GetError()}");

        // Configure low-latency swapchain. Fallback to Immediate if unsupported, VSync otherwise
        SDL.SetGPUSwapchainParameters(gpuDevice, Window, SDL.GPUSwapchainComposition.SDR, SDL.GPUPresentMode.Mailbox); 
        SDL.SetGPUAllowedFramesInFlight(gpuDevice, 1);
        var swapchainFormat = SDL.GetGPUSwapchainTextureFormat(gpuDevice, Window);
        
        gui.Initialize(gpuDevice, swapchainFormat, new DefaultGuiAssets());
        
        SDL.SetWindowTitle(Window, $"{title} - {SDL.GetGPUDeviceDriver(gpuDevice)}");
        
        return base.OnInit();
    }
    
    protected override SDL.AppResult OnIterate()
    {
        var cmdBuf = SDL.AcquireGPUCommandBuffer(gpuDevice);
        if (cmdBuf == IntPtr.Zero) {
            return SDL.AppResult.Continue;
        }
        
        // Acquires swapchain texture and waits if GPU is behind
        if (!SDL.WaitAndAcquireGPUSwapchainTexture(cmdBuf, Window, out var swapchainTexture, out var width, out var height)
            || swapchainTexture == IntPtr.Zero || width == 0 || height == 0)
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