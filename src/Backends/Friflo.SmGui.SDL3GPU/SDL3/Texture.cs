// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Friflo.SmGui;
using SDL3;


// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;

public sealed class Sdl3Texture : NativeTexture
{
    private             IntPtr          device;
    private             IntPtr          texture;
    private             bool            isDisposed;
    public              IntPtr          Texture     => !isDisposed ? texture : throw TextureDisposedException();
    public   override   bool            IsDisposed  => isDisposed;

    internal Sdl3Texture(IntPtr device, string name, int width, int height, byte[] rgbaPixels, IntPtr texture)
        : base(name, rgbaPixels, width, height)
    {
        this.device  = device;
        this.texture = texture;
    }

    public override void Dispose() {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        SDL.ReleaseGPUTexture(device, texture);
        texture = IntPtr.Zero;
    }
}