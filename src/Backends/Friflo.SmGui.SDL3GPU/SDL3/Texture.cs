// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if false

using Friflo.SmGui;


// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;


public sealed class Sdl3Texture : NativeTexture
{
    private             GpuTextureView  textureView;
    private             bool            isDisposed;
    public              GpuTextureView  TextureView => !isDisposed ? textureView : throw TextureDisposedException();
    public   override   bool            IsDisposed  => isDisposed;

    internal Sdl3Texture(string name, int width, int height, byte[] rgbaPixels, GpuTextureView textureView)
        : base(name, rgbaPixels, width, height)
    {
        this.textureView = textureView;
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        textureView.texture.Dispose();
        textureView = default;
    }
}

#endif