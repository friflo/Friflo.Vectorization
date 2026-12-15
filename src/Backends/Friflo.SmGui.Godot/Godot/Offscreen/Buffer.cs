// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

// file: Buffer.cs
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Godot;

// ReSharper disable ConvertToAutoProperty
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


internal sealed class GodotOffscreenBuffer<T> : SmBuffer<T> where T : unmanaged
{
    private  readonly   RenderingDevice rd;
    private  readonly   Rid             bufferRid;
    internal readonly   Rid             arrayRid;
    private  readonly   Memory<T>       memory;

    public   override   Memory<T>       Memory => memory;

    public GodotOffscreenBuffer(GodotOffscreenGuiBackend backend, int length, bool isVertexBuffer)
    {
        var byteSize    = (uint)(length * Unsafe.SizeOf<T>());
        rd              = backend.rd;
        
        if (isVertexBuffer) {
            var bytes       = new byte[byteSize];
            var vertices    = Unsafe.As<byte[], T[]>(ref bytes);
            memory          = new Memory<T>(vertices);
            bufferRid       = rd.VertexBufferCreate(byteSize, bytes);
            var buffers     = new global::Godot.Collections.Array<Rid> { bufferRid };
            arrayRid        = rd.VertexArrayCreate((uint)length, backend.vertexFormat, buffers);
        } else {
            var bytes       = new byte[byteSize];
            var indices     = Unsafe.As<byte[], T[]>(ref bytes);
            memory          = new Memory<T>(indices);
            bufferRid       = rd.IndexBufferCreate((uint)length, RenderingDevice.IndexBufferFormat.Uint32, bytes);
            arrayRid        = rd.IndexArrayCreate(bufferRid, 0, (uint)length);
        }
    }

    public override void Dispose()
    {
        if (arrayRid.IsValid) {
            rd.FreeRid(arrayRid);
        }
        if (bufferRid.IsValid) {
            rd.FreeRid(bufferRid);
        }
    }

    public override void Write(int start, int length)
    {
        if (!bufferRid.IsValid || length <= 0 || start < 0 || start + length > memory.Length) {
            return;
        }

        int elementSize = Unsafe.SizeOf<T>();
        uint offset     = (uint)(start * elementSize);
        uint size       = (uint)(length * elementSize);
        var bytes       = MemoryMarshal.AsBytes(memory.Span.Slice(start, length));
        rd.BufferUpdate(bufferRid, offset, size, bytes);
    }
}