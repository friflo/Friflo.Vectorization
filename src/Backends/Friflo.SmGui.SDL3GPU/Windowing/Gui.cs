// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


// ReSharper disable UnusedMember.Global
// ReSharper disable ConvertToPrimaryConstructor

using System;
using System.Numerics;
using SDL3;

// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.SDL3GPU;


/// <summary>
/// Utility class to integrate <b>SmGui</b> in a <b>SDL3 GUI</b> window.
/// </summary>
public sealed class Sdl3GpuGui
{
    public              ClientAction    ClientAction    { get => localHost.ClientAction; set => localHost.ClientAction = value; }
    public              SmGuiApp?       App             { get; private set; }
    public              LocalHost       LocalHost       =>  localHost;
    public              nint            Device          => device;

    private readonly    LocalHost       localHost;
    private readonly    Sdl3GpuInput    input     = new();
    private             Sdl3GpuBackend? guiBackend;
    private             Sdl3GpuBatch?   batch;
    private readonly    CreateGuiApp    createGuiApp;
    private readonly    Sdl3Cursor      sdlCursor = new();
    private             nint            device;
    
    public Sdl3GpuGui(CreateGuiApp createGuiApp) {
        this.createGuiApp = createGuiApp;
        localHost = new LocalHost {
            RuntimeEventHandler = Sdl3EventHandler.Instance
        };
    }
    
    public void Initialize(nint window, IGuiAssets assets)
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
        
        guiBackend  = new Sdl3GpuBackend(device, swapchainFormat, assets);
        App         = createGuiApp(new GuiContext(guiBackend, localHost));
        batch       = guiBackend.CreateBatch(localHost, SmBatch.DefaultVertexCount);
    }

    public void Draw(IntPtr commandBuffer, in SDL.GPUColorTargetInfo colorTarget, int width, int height)
    {
        using var stats = new FrameStatsScope(batch);
        
        localHost.NewFrame();
        App?.RenderApp(batch!, width, height);
        batch?.DrawCommandList(commandBuffer, colorTarget);
        
        sdlCursor.SetCursor(localHost.input.CurrentCursor);
    }

    public void Dispose()
    {
        App?.Shutdown();
        App = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
        input.Dispose();
        sdlCursor.Shutdown();
        
        SDL.DestroyGPUDevice(device);
        device = IntPtr.Zero;
    }

    public void HandleEvent(in SDL.Event ev)
    {
        if (App != null) {
            input.HandleGuiInput(localHost, ev,  new Vector2(1, 1)); // wgpuHost.DpiScale);
        }
    }
}
