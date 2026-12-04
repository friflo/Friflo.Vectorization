// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Godot;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


public sealed class GodotTexture : NativeTexture
{
    public   readonly   ImageTexture    imageTexture;
    private             bool            isDisposed;
    public   override   bool            IsDisposed => isDisposed;

    internal GodotTexture(ImageTexture imageTexture, byte[] pixels, string name)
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
        imageTexture.Dispose();
    }
}