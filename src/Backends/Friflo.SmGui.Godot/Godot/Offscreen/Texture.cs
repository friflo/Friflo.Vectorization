// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Godot;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Godot;


public sealed class GodotOffscreenTexture : NativeTexture
{
    private readonly    RenderingDevice?    rd;
    private             Rid                 textureRid;
    private             bool                isDisposed;

    public              Rid                 TextureRid      => isDisposed ? default : textureRid;
    public   override   bool                IsDisposed      => isDisposed;

    internal GodotOffscreenTexture(RenderingDevice? rd, Rid textureRid, byte[] pixels, int width, int height, string name)
        : base(name, pixels, width, height)
    {
        this.rd         = rd;
        this.textureRid = textureRid;
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        if (rd != null && textureRid.IsValid) {
            rd.FreeRid(textureRid);
            textureRid = default;
        }
    }
}
