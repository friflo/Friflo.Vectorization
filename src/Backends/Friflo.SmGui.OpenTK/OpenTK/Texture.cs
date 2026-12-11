// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Common.Input;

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

public static  class OpenTkUtils
{
    public static WindowIcon LoadWindowIcon(IGuiAssets assets)
    {
        var imageName = "Friflo.SmGui.OpenTK.Assets.opentk-blue-hexagon.png";
        using var stream = typeof(OpenTkTexture).Assembly.GetManifestResourceStream(imageName)!;
        var imageAsset = assets.LoadImage(stream, SmColorComponents.RedGreenBlueAlpha);
        var image = new Image(imageAsset.width, imageAsset.height, imageAsset.data);
        return new WindowIcon(image);
    }
}