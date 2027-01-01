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
    public              ClientAction    ClientAction { get => localHost.ClientAction; set => localHost.ClientAction = value; }
    public              SmGuiApp?       App          { get; private set; }
    public              LocalHost       LocalHost    =>  localHost;

    private readonly    LocalHost       localHost;
    private readonly    Sdl3GpuInput    input     = new();
    private             Sdl3GpuBackend? guiBackend;
    private             Sdl3GpuBatch?   batch;
    private readonly    CreateGuiApp    createGuiApp;
    private readonly    Sdl3Cursor      sdlCursor = new();
    
    public Sdl3GpuGui(CreateGuiApp createGuiApp) {
        this.createGuiApp = createGuiApp;
        localHost = new LocalHost {
            RuntimeEventHandler = Sdl3EventHandler.Instance
        };
    }
    
    public void Initialize(nint device, SDL.GPUTextureFormat swapchainFormat, IGuiAssets assets)
    {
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
    }

    public void HandleEvent(in SDL.Event ev)
    {
        if (App != null) {
            input.HandleGuiInput(localHost, ev,  new Vector2(1, 1)); // wgpuHost.DpiScale);
        }
    }
}
