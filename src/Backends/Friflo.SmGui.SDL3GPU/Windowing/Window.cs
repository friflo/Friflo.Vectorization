// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.ExceptionServices;
using SDL3;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;


internal struct InitOptions {
    public  string          title;
    public  int             width;
    public  int             height;
    public  CreateGuiApp?   createGuiApp;
    public  IGuiAssets      assets;
}


public class Sdl3GpuWindow
{
#region private fields
    private             nint                    window;
    private             nint                    device;
    private             ExceptionDispatchInfo?  callbackException;
    // --- SmGui fields
    private readonly    InitOptions             initOptions;
    
    private readonly    Sdl3GpuGui              gui;
#endregion

    public Sdl3GpuWindow(string title, int width, int height, CreateGuiApp createGuiApp, IGuiAssets assets)
    {
        initOptions = new InitOptions{ title = title, width = width, height = height, createGuiApp = createGuiApp, assets = assets };
        gui = new Sdl3GpuGui(createGuiApp);
    }
    
    public int Run()
    {
        SDL.SetMainReady();
        var result = SDL.EnterAppMainCallbacks(0, null, AppInit, AppIterate, AppEvent, AppQuit);
        callbackException?.Throw();
        return result;
    }
    
#region SDL3 lifecycle callbacks
    private SDL.AppResult AppInit(ref IntPtr appState, int argc, string[]? argv)
    {
        try { return OnInit(); }
        catch (Exception exception)   { return Capture(exception); }
    }
    
    private void AppQuit(IntPtr appState, SDL.AppResult result)
    {
        try { OnQuit(); }
        catch (Exception exception)   { Capture(exception); }
    }
    
    private SDL.AppResult AppIterate(IntPtr appState)
    {
        try { return OnIterate(); }
        catch (Exception exception)   { return Capture(exception); }
    }
    
    private SDL.AppResult AppEvent(IntPtr appState, ref SDL.Event ev)
    {
        try { return OnEvent(ev); }
        catch (Exception exception)   { return Capture(exception); }
    }
    
    private SDL.AppResult Capture(Exception exception)
    {
        callbackException ??= ExceptionDispatchInfo.Capture(exception);
        return SDL.AppResult.Failure;
    }
#endregion
    
    private void CreateWindow()
    {
        var windowFlags = SDL.WindowFlags.Hidden | SDL.WindowFlags.Resizable;
        if (OperatingSystem.IsMacOS()) {
            windowFlags |= SDL.WindowFlags.Metal | SDL.WindowFlags.HighPixelDensity;
        }
        window = SDL.CreateWindow(initOptions.title, initOptions.width, initOptions.height, windowFlags);
        if (window == IntPtr.Zero) throw new Exception($"Failed to create window: {SDL.GetError()}");
        gui.LocalHost.ClientAction = new Sdl3ClientAction(window);
    }
    
    /// <summary> Init SDL3 and create window </summary>
    private SDL.AppResult OnInit()
    {
        CreateWindow();

        OnSystemThemeChanged();

        SDL.ShowWindow(window);
        
        CreateSdl3Host();
        
        var driver = SDL.GetGPUDeviceDriver(device);
        SDL.SetWindowTitle(window, $"{initOptions.title} - {driver}");
        
        return SDL.AppResult.Continue;
    }
    
    private void CreateSdl3Host()
    {
        // Create GPU device for the compiled SPIR-V shaders
        var format = SDL.GPUShaderFormat.SPIRV | SDL.GPUShaderFormat.DXIL | SDL.GPUShaderFormat.MetalLib;
        // format = SDL.GPUShaderFormat.SPIRV; // check Vulkan on Windows
        const bool debugMode = false; // true decrease perf by 50%
        
        device = SDL.CreateGPUDevice(format, debugMode, null);

        if (device == IntPtr.Zero) {
            throw new InvalidOperationException($"SDL.CreateGPUDevice failed: {SDL.GetError()}");
        }

        // Claim the SDL window to create its swapchain on the GPU device
        if (!SDL.ClaimWindowForGPUDevice(device, window)) {
            throw new InvalidOperationException($"SDL.ClaimWindowForGPUDevice failed: {SDL.GetError()}");
        }

        // Configure low-latency swapchain settings after creating the GPU device and claiming the window
        SDL.SetGPUSwapchainParameters(device, window, SDL.GPUSwapchainComposition.SDR, SDL.GPUPresentMode.Mailbox); // Fallback to Immediate if unsupported, VSync otherwise
        SDL.SetGPUAllowedFramesInFlight(device, 1);

        // --- setup GPU resources
        var swapchainFormat = SDL.GetGPUSwapchainTextureFormat(device, window); // SDL.GPUTextureFormat.R8G8B8A8Unorm
        
        gui.Initialize(device, swapchainFormat, initOptions.assets);
        SetWindowSize();
    }
    
    
    private void OnSystemThemeChanged() => SetDefaultWindowIcon();
    
    private void SetDefaultWindowIcon()
    {
        var image = "Friflo.SmGui.SDL3GPU.Assets.sdl.bmp.gz";
        
        using var stream = typeof(Sdl3GpuWindow).Assembly.GetManifestResourceStream(image);
        if (stream != null) {
            using var gzipStream = new GZipStream(stream, CompressionMode.Decompress);
            SetWindowIcon(gzipStream);
        }
    }
    
    private void SetWindowIcon(Stream stream)
    {
        var io = SDL.IOFromStream(stream);
        var surface = SDL.LoadBMPIO(io.Handle, false);
        if (surface != IntPtr.Zero) {
            SDL.SetWindowIcon(window, surface);
            SDL.DestroySurface(surface);
        }
    }
    
    private void SetWindowSize()
    {
//        SDL.GetWindowSizeInPixels(window, out var pixelWidth, out var pixelHeight);
//        SDL.GetWindowSize(window, out int windowWidth, out int windowHeight);
        
//        var swapchainFormat = SDL.GetGPUSwapchainTextureFormat(device, window);
//        wgpuHost?.ResizeTarget(pixelWidth, pixelHeight, windowWidth, windowHeight);
//        renderer?.OnWindowChanged(pixelWidth, pixelHeight);
    }
    
    
    private SDL.AppResult OnIterate()
    {
        var cmdBuf = SDL.AcquireGPUCommandBuffer(device);
        if (cmdBuf == IntPtr.Zero) {
            return SDL.AppResult.Continue;
        }

        // Acquires swapchain texture and waits if GPU is behind; returns false on minimize/error
        if (!SDL.WaitAndAcquireGPUSwapchainTexture(cmdBuf, window, out var swapchainTexture, out var width, out var height)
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
    
    private SDL.AppResult OnEvent(in SDL.Event ev)
    {
        var type = (SDL.EventType)ev.Type;
        switch (type)
        {
            case SDL.EventType.Quit:
                return SDL.AppResult.Success;
            case SDL.EventType.WindowRestored:
            case SDL.EventType.WindowExposed:
            case SDL.EventType.WindowPixelSizeChanged:
                SetWindowSize();
                break;
            case SDL.EventType.SystemThemeChanged:
                OnSystemThemeChanged();
                break;
            default:
                if (ev.Type == Sdl3EventHandler.NotifyEventReadyType) {
                    // Console.WriteLine($"{ev.Type}: {TimeSpan.FromMicroseconds((SDL.GetTicksNS() - ev.User.Timestamp) / 1000.0)}");
                    Sdl3EventHandler.Instance.ProcessEvents(); // calls SmSessionLoop.IterateSessions()
                }
                break;
        }
        gui.HandleEvent(ev);
        return SDL.AppResult.Continue;
    }
    
    private void OnQuit()
    {
        gui.Dispose();
        
        SDL.ReleaseWindowFromGPUDevice(device, window);
        SDL.DestroyGPUDevice(device);
        device = IntPtr.Zero;
        
        SDL.DestroyWindow(window);
        window = IntPtr.Zero;
        
        SDL.Quit();
    }
}


