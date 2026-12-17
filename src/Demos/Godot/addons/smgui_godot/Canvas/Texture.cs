// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Godot;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


internal sealed class GodotCanvasTexture : NativeTexture
{
    private             ImageTexture?   imageTexture;
    private             bool            isDisposed;
    public              ImageTexture    ImageTexture    => imageTexture ?? throw TextureDisposedException();
    public   override   bool            IsDisposed      => isDisposed;

    internal GodotCanvasTexture(ImageTexture imageTexture, byte[] pixels, string name)
        : base(name, pixels, imageTexture.GetWidth(), imageTexture.GetWidth())
    {
        this.imageTexture = imageTexture;
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        imageTexture?.Dispose();
        imageTexture = null;
    }
}