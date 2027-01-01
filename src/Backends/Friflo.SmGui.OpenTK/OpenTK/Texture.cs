// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using OpenTK.Graphics.OpenGL4;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.OpenTK;


public sealed class OpenTkTexture : NativeTexture
{
    private             int     textureId;
    private             bool    isDisposed;
    public              int     TextureId   => !isDisposed ? textureId : throw TextureDisposedException();
    public   override   bool    IsDisposed  => isDisposed;
    
    public OpenTkTexture(int textureId, int width, int height, string label, byte[] pixels)
        : base(label, pixels, width, height)
    {
        this.textureId = textureId;
    }

    public override void Dispose() {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        GL.DeleteTexture(textureId);
        textureId = 0;
    }
}