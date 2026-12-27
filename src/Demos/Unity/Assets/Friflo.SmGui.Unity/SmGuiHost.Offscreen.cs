// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable


using UnityEngine;
using UnityEngine.Experimental.Rendering;

// ReSharper disable UseNullPropagation
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


public sealed partial class SmGuiHost
{
    private         RenderTexture?      outputTexture;
    private         int                 targetWidth;
    private         int                 targetHeight;
    
    private bool EnsureOffscreenTarget(int width, int height)
    {
        if (outputTexture is not null && targetWidth == width && targetHeight == height) {
            return true;
        }

        FreeOffscreenTarget();
        targetWidth  = width;
        targetHeight = height;
        
        var desc = new RenderTextureDescriptor(width, height) {
            graphicsFormat = GraphicsFormat.R8G8B8A8_SRGB,
            depthBufferBits = 0,
            msaaSamples = 1,
            mipCount = 0,
            useMipMap = false,
            autoGenerateMips = false,
            sRGB = false
        };

        var rt = new RenderTexture(desc) { name = "SmGuiOutputTexture", hideFlags = HideFlags.HideAndDontSave };
        rt.Create();
        outputTexture = rt;
        return outputTexture is not null;
    }
    
    private void FreeOffscreenTarget()
    {
        if (outputTexture is not null) {
            if (outputTexture != null) {
                outputTexture.Release();
            }
            outputTexture = null;
        }
        targetWidth = 0;
        targetHeight = 0;
    }
    
    private void UpdateOutputState(int width, int height)
    {
        var tex   = outputTexture;
        var image = outputImage;
        if (batch == null || tex is null || width <= 0 || height <= 0) {
            lastWidth = 0;
            lastHeight = 0;
            if (image is not null) { image.texture = null; }
            return;
        }

        bool sizeChanged = lastWidth != width || lastHeight != height;
        if (sizeChanged || lastTexture != tex || !Application.isPlaying) {
            lastWidth   = width;
            lastHeight  = height;
            lastTexture = tex;
            if (image is not null) {
                image.texture = tex;
                // Flip UV if the offscreen RT is upside down relative to uGUI.
                image.uvRect = new Rect(0f, 1f, 1f, -1f);
            }
        }
    }
}