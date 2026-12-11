// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Raylib_cs;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Raylib;


public class RaylibTexture : NativeTexture
{
    private             Texture2D   texture2D;
    private             bool        disposed;
    public              Texture2D   Texture2D   => !disposed ? texture2D    : throw TextureDisposedException();
    public              uint        TextureId   => !disposed ? texture2D.Id : throw TextureDisposedException();
    public   override   bool        IsDisposed  => disposed;


    internal RaylibTexture(Texture2D texture2D, byte[] pixels, string name)
        : base(name, pixels, texture2D.Width, texture2D.Height)
    {
        this.texture2D = texture2D;
    }

    public override void Dispose()
    {
        if (disposed) {
            return;
        }
        disposed = true;
        if (texture2D.Id != 0) {
            Rlgl.UnloadTexture(texture2D.Id);
            texture2D = default;
        }
        GC.SuppressFinalize(this);
    }
}