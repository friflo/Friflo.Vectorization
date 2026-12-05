// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


using Microsoft.Xna.Framework.Graphics;


// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MonoGame;

public sealed class MonoGameTexture : NativeTexture
{
    private             Texture2D?  texture2D;
    private             bool        isDisposed;
    public              Texture2D   Texture2D  => texture2D ?? throw TextureDisposedException();
    public   override   bool        IsDisposed => isDisposed;

    internal MonoGameTexture(Texture2D texture2D, byte[] pixels, string name)
        : base(name, pixels, texture2D.Width, texture2D.Height)
    {
        this.texture2D = texture2D;
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        texture2D?.Dispose();
        texture2D = null;
    }
}