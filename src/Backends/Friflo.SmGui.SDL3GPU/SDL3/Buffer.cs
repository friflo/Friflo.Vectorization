// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


using System;
using System.Runtime.InteropServices;
using SDL3;


// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;

internal sealed class Sdl3Buffer<T> : SmBuffer<T> where T : unmanaged
{
    private  readonly   IntPtr          device;
    internal readonly   IntPtr          buffer;
    private  readonly   T[]             hostArray;
    private  readonly   bool            isIndexBuffer;
    private  readonly   nint            transferBuffer;  
    
    public   override   Memory<T>       Memory => hostArray;

    public Sdl3Buffer(IntPtr device, int count, bool isIndexBuffer)
    {
        this.device         = device;
        hostArray           = new T[count];
        this.isIndexBuffer  = isIndexBuffer;
        
        var byteSize = (uint)(count * Marshal.SizeOf<T>());
        var usage = isIndexBuffer ? SDL.GPUBufferUsageFlags.Index : SDL.GPUBufferUsageFlags.Vertex;
        
        var createInfo = new SDL.GPUBufferCreateInfo {
            Usage = usage,
            Size  = (uint)(count * Marshal.SizeOf<T>())
        };
        buffer = SDL.CreateGPUBuffer(device, createInfo);
        
        var transferInfo = new SDL.GPUTransferBufferCreateInfo {
            Usage = SDL.GPUTransferBufferUsage.Upload,
            Size  = byteSize
        };
        transferBuffer = SDL.CreateGPUTransferBuffer(device, transferInfo);
    }

    public override void Dispose()
    {
        SDL.ReleaseGPUBuffer(device, buffer);
        SDL.ReleaseGPUTransferBuffer(device, transferBuffer);
    }

    public override void Write(int start, int length)
    {
        if (!isIndexBuffer) {
            return;
        }
        var cmd = SDL.AcquireGPUCommandBuffer(device);
        
        UploadBuffer(cmd, start, length);
        
        var success = SDL.SubmitGPUCommandBuffer(cmd);
    }
    
    internal unsafe void UploadBuffer (nint cmd, int start, int length)
    {
        var copyPass = SDL.BeginGPUCopyPass(cmd);
        
        var mapped = SDL.MapGPUTransferBuffer(device, transferBuffer, false);

        var byteSize = (uint)(length * Marshal.SizeOf<T>());
        fixed (T* src = &hostArray[start]) {
            Buffer.MemoryCopy(src, (void*)mapped, byteSize, byteSize);
        }
        SDL.UnmapGPUTransferBuffer(device, transferBuffer);

        var srcLocation = new SDL.GPUTransferBufferLocation {
            TransferBuffer = transferBuffer,
            Offset          = 0
        };
        var dstRegion = new SDL.GPUBufferRegion {
            Buffer = buffer,
            Offset = (uint)(start * Marshal.SizeOf<T>()),
            Size   = byteSize
        };
        SDL.UploadToGPUBuffer(copyPass, srcLocation, dstRegion, true);

        SDL.EndGPUCopyPass(copyPass);
    }
}

