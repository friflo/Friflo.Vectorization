// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Friflo.SmGui.TUI;

// ReSharper disable NotAccessedField.Global
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Headless;


internal sealed class CpuTexture : NativeTexture
{
    internal readonly   TuiSixel    sixel;
    private             bool        disposed;
    public   override   bool        IsDisposed => disposed;


    internal CpuTexture(string name, int width, int height, byte[] rgbaPixels)
    : base(name, rgbaPixels, width, height)
    {
        sixel = new TuiSixel(width, height, rgbaPixels);
    }

    public override void Dispose() {
        disposed = true;
    }
}
