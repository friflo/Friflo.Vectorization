// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.ExceptionServices;
using SDL3;

// ReSharper disable MemberCanBeProtected.Global
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;


public class Sdl3GpuWindow
{
    public  nint                    Window => window;
#region private fields
    private nint                    window;
    private ExceptionDispatchInfo?  callbackException;
#endregion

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
    
    protected void CreateWindow(string title, int width, int height)
    {
        var windowFlags = SDL.WindowFlags.Hidden | SDL.WindowFlags.Resizable;
        if (OperatingSystem.IsMacOS()) {
            windowFlags |= SDL.WindowFlags.Metal | SDL.WindowFlags.HighPixelDensity;
        }
        window = SDL.CreateWindow(title, width, height, windowFlags);
        if (window == IntPtr.Zero) throw new Exception($"Failed to create window: {SDL.GetError()}");
    }
    
    /// <summary> Init SDL3 and create window </summary>
    protected virtual SDL.AppResult OnInit() => SDL.AppResult.Continue;
    
    protected void SetSdlWindowIcon()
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
    
    private void OnWindowSizeChanged() { }
    
    protected virtual SDL.AppResult OnIterate() => SDL.AppResult.Continue;
    
    protected virtual SDL.AppResult OnEvent(in SDL.Event ev)
    {
        var type = (SDL.EventType)ev.Type;
        switch (type)
        {
            case SDL.EventType.Quit:
                return SDL.AppResult.Success;
            case SDL.EventType.WindowRestored:
            case SDL.EventType.WindowExposed:
            case SDL.EventType.WindowPixelSizeChanged:
                OnWindowSizeChanged();
                break;
            default:
                if (ev.Type == Sdl3EventHandler.NotifyEventReadyType) {
                    // Console.WriteLine($"{ev.Type}: {TimeSpan.FromMicroseconds((SDL.GetTicksNS() - ev.User.Timestamp) / 1000.0)}");
                    Sdl3EventHandler.Instance.ProcessEvents(); // calls SmSessionLoop.IterateSessions()
                }
                break;
        }
        return SDL.AppResult.Continue;
    }
    
    protected virtual void OnQuit()
    {
        SDL.DestroyWindow(window);
        window = IntPtr.Zero;
        
        SDL.Quit();
    }
}


