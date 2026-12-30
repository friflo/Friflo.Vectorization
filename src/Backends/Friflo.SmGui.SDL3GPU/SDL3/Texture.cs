// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using SDL3;


// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;

public sealed class Sdl3Texture : NativeTexture
{
    private             IntPtr          device;
    private             IntPtr          texture;
    private             bool            isDisposed;
    public              IntPtr          Texture     => !isDisposed ? texture : throw TextureDisposedException();
    public   override   bool            IsDisposed  => isDisposed;

    internal Sdl3Texture(IntPtr device, string name, int width, int height, byte[] rgbaPixels)
        : base(name, rgbaPixels, width, height)
    {
        this.device  = device;
        var texInfo = new SDL.GPUTextureCreateInfo {
            Type                = SDL.GPUTextureType.TextureType2D,
            Format              = SDL.GPUTextureFormat.R8G8B8A8Unorm,  //GPU_TEXTUREFORMAT_R8G8B8A8_UNORM,
            Usage               = SDL.GPUTextureUsageFlags.Sampler,
            Width               = (uint)width,
            Height              = (uint)height,
            LayerCountOrDepth   = 1,
            NumLevels           = 1
        };
        texture = SDL.CreateGPUTexture(device, texInfo);
    }

    public override void Dispose() {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        SDL.ReleaseGPUTexture(device, texture);
        texture = IntPtr.Zero;
    }
    
    internal void UploadTexture()
    {
        var byteSize = (uint)(width * height * 4);
        var transferInfo = new SDL.GPUTransferBufferCreateInfo {
            Usage = SDL.GPUTransferBufferUsage.Upload,
            Size  = byteSize
        };
        var transferBuffer = SDL.CreateGPUTransferBuffer(device, transferInfo);
        
        var mapped = SDL.MapGPUTransferBuffer(device, transferBuffer, false);
        
        unsafe {
            Span<byte> target = new Span<byte>(mapped.ToPointer(), (int)byteSize);
            Pixels.CopyTo(target);
        }
        
        SDL.UnmapGPUTransferBuffer(device, transferBuffer);

        var cmd = SDL.AcquireGPUCommandBuffer(device);
        var copyPass = SDL.BeginGPUCopyPass(cmd);

        var src = new SDL.GPUTextureTransferInfo {
            TransferBuffer  = transferBuffer,
            Offset          = 0,
            PixelsPerRow    = (uint)width,
            RowsPerLayer    = (uint)height
        };
        var dst = new SDL.GPUTextureRegion {
            Texture     = texture,
            MipLevel    = 0,
            Layer       = 0,
            X           = 0,
            Y           = 0,
            Z           = 0,
            W           = (uint)width,
            H           = (uint)height,
            D           = 1
        };
        SDL.UploadToGPUTexture(copyPass, src, dst, false);

        SDL.EndGPUCopyPass(copyPass);
        var success = SDL.SubmitGPUCommandBuffer(cmd);

        // Wait for the upload before releasing the staging buffer in this synchronous helper
        SDL.WaitForGPUIdle(device);                                     // TODO really necessary?
        SDL.ReleaseGPUTransferBuffer(device, transferBuffer);
    }
    
}