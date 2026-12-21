// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using UnityEngine;
using UnityEngine.Experimental.Rendering;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Unity;


public sealed class UnityOffscreenTexture : NativeTexture
{
    private             Texture2D?  texture;
    private             bool        isDisposed;

    public              Texture2D?  Texture     => isDisposed ? null : texture;
    public   override   bool        IsDisposed  => isDisposed;

    internal UnityOffscreenTexture(byte[] rgbaPixels, int width, int height, FilterMode filterMode, string name)
        : base(name, rgbaPixels, width, height)
    {
        if (width > 0 && height > 0) {
            // Use SRGB format so sampling sRGB pixel buffers matches the unchanged shader.
            texture = new Texture2D(width, height, GraphicsFormat.R8G8B8A8_SRGB, TextureCreationFlags.None) {
                name = name,
                filterMode = filterMode,
                wrapMode = TextureWrapMode.Clamp
            };
            if (rgbaPixels.Length > 0) {
                texture.LoadRawTextureData(rgbaPixels);
                texture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            }
        }
    }

    public override void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        if (texture != null) {
            Object.DestroyImmediate(texture);
            texture = null;
        }
    }
}