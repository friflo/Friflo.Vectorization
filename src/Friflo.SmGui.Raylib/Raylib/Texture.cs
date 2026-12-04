// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Raylib_cs;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Raylib;


public class RaylibTexture : NativeTexture
{
    public   readonly   Texture2D   native;
    private             bool        disposed;
    public   override   bool        IsDisposed => disposed;

    internal            uint        Id  => native.Id;

    internal RaylibTexture(Texture2D native, byte[] pixels, string name)
        : base(name, pixels, native.Width, native.Height)
    {
        this.native = native;
    }

    public override void Dispose()
    {
        if (disposed) {
            return;
        }
        disposed = true;
        if (native.Id != 0) {
            Rlgl.UnloadTexture(native.Id);
        }
        GC.SuppressFinalize(this);
    }
}