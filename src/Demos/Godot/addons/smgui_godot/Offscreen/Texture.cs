// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Godot;
using Godot.Collections;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Godot;


public sealed class GodotOffscreenTexture : NativeTexture
{
    private readonly    RenderingDevice rd;
    private             Rid             textureRid;
    private             bool            isDisposed;

    public              Rid             TextureRid      => isDisposed ? default : textureRid;
    public   override   bool            IsDisposed      => isDisposed;

    internal GodotOffscreenTexture(RenderingDevice rd, byte[] rgbaPixels, int width, int height, string name)
        : base(name, rgbaPixels, width, height)
    {
        this.rd = rd;

        if (width > 0 && height > 0) {
            var format = new RDTextureFormat {
                Width       = (uint)width,
                Height      = (uint)height,
                Format      = RenderingDevice.DataFormat.R8G8B8A8Unorm,
                TextureType = RenderingDevice.TextureType.Type2D,
                Samples     = RenderingDevice.TextureSamples.Samples1,
                UsageBits   = RenderingDevice.TextureUsageBits.SamplingBit |
                              RenderingDevice.TextureUsageBits.CanCopyToBit
            };
            textureRid = rgbaPixels.Length > 0
                ? rd.TextureCreate(format, new RDTextureView(), new Array<byte[]> { rgbaPixels })
                : rd.TextureCreate(format, new RDTextureView());
        }
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        if (textureRid.IsValid) {
            rd.FreeRid(textureRid);
            textureRid = default;
        }
    }
}
