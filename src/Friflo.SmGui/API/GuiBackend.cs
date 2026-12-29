// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.IO;


// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Global
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui;


public abstract class SmBuffer<T> : IDisposable where T : unmanaged
{
    public  abstract    void        Dispose();
    public  abstract    Memory<T>   Memory { get; }
    public  abstract    void        Write(int start, int length);
    
    public  override    string      ToString() => $"{typeof(T).Name}[{Memory.Length}]";
}


/// <summary> Same flags as WGPU enum TextureUsage </summary>
[Flags]
public enum SmTextureUsage
{
  None                  = 0,
  CopySrc               = 1,
  CopyDst               = 2,
  TextureBinding        = 4,
  StorageBinding        = 8,
  RenderAttachment      = 16,
  TransientAttachment   = 32,
}

/// <summary>
/// Base class of a graphics backend: owns the GPU resources shared by all GUIs of a process.<br/>
/// A backend creates vertex / index buffers, textures and fonts. Typically, one backend exists per process.
/// </summary>
/// <remarks>
/// A backend is independent of any GUI state. Window positions, scroll positions and input belong to a
/// <see cref="GuiHost"/>, so many independent GUIs can use the same backend.<br/>
/// Backends are implemented by backend packages (e.g. Unity, Godot, MonoGame, OpenTK, Raylib, KNI, Skia, wgpu, Avalonia, MAUI, etc).<br/>
/// <see cref="SmGuiApp"/>s receive a backend via <see cref="GuiContext"/> and use it to create textures or fonts.
/// </remarks>
public abstract class SmGuiBackend : IDisposable
{
    private             SmFont?     defaultFont;
    protected readonly  IGuiAssets  assets;
    public              IGuiAssets  Assets      => assets;
    
    public    virtual   SmFont      DefaultFont => defaultFont ??= assets.CreateDefaultFont(this);

    protected internal  abstract    SmBuffer<Vertex2D>  CreateVertexBuffer(int vertexCount);
    protected internal  abstract    SmBuffer<uint>      CreateIndexBuffer(int indexCount);
    
    public abstract SmTexture       CreateTexture(string name, int width, int height, byte[] rgbaPixels);
    public abstract SmTexture       LoadTexture(Stream stream, string name, SmTextureUsage usage = SmTextureUsage.TextureBinding | SmTextureUsage.CopyDst);
    
    
    protected SmGuiBackend(IGuiAssets assets)
    {
        this.assets = assets;
    }
    
    protected void InitBatch(SmBatch batch)
    {
        batch.InitBatch();
        batch.guiState.SetDefaultStyle(batch);
    }
    
    public virtual void Dispose()
    {
        defaultFont?.DisposeInternal();
    }
    
    public SmFont CreateBMFont(ReadOnlySpan<char> fntContent, Stream fontAtlas, string name)
    {
        var image = assets.LoadImage(fontAtlas, SmColorComponents.RedGreenBlueAlpha);
        return SmFont.CreateBMFont(this, fntContent, image, name, true);
    }
    
    /// <summary> E.g. <c>backend.CreateTtfFont(ttf, 48, 256, 256, 32, 95, "Monocraft");</c> </summary>
    public SmFont CreateTtfFont(Stream ttfStream, float fontSize, int width, int height, int firstChar, int charCount, string name)
    {
        SmFont.AssertTextureDimension(width, height);
        
        var alphaBitmapTarget = new byte[width * height];
        var asset = assets.LoadTrueTypeFont(ttfStream, fontSize, width, height, alphaBitmapTarget, firstChar, charCount);
        
        return SmFont.CreateTtfFont(this, asset, alphaBitmapTarget, fontSize, width, height, name, true);
    }
}