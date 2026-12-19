// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

// file: Buffer.cs
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Godot;
using Godot.Collections;

// ReSharper disable ConvertToAutoProperty
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


internal sealed class GodotOffscreenBuffer<T> : SmBuffer<T> where T : unmanaged
{
    private  readonly   RenderingDevice rd;
    internal readonly   Rid             bufferRid;
    internal readonly   Rid             arrayRid;
    private  readonly   Memory<T>       memory;

    public   override   Memory<T>       Memory => memory;

    public GodotOffscreenBuffer(GodotGuiBackend backend, int length, bool isVertexBuffer)
    {
        var pipeline    = backend.pipeline;
        var byteSize    = (uint)(length * Unsafe.SizeOf<T>());
        rd              = pipeline.rd;
        
        if (isVertexBuffer) {
            var vertices    = new T[length];
            var bytes       = MemoryMarshal.AsBytes(vertices);
            memory          = new Memory<T>(vertices);
            bufferRid       = rd.VertexBufferCreate(byteSize, bytes, 0);
#if GODOT4_6_OR_GREATER
            // Use a single buffer binding shared via RDVertexAttribute.Binding in Godot 4.6+.
            var buffers     = new Array<Rid> { bufferRid };
#else
            // Provide one buffer entry per vertex attribute for Godot 4.5 compatibility.
            var buffers     = new Array<Rid> { bufferRid, bufferRid, bufferRid };
#endif
            arrayRid        = rd.VertexArrayCreate((uint)length, pipeline.vertexFormat, buffers);
        } else {
            var indices     = new T[length];
            var bytes       = MemoryMarshal.AsBytes(indices);
            memory          = new Memory<T>(indices);
            bufferRid       = rd.IndexBufferCreate((uint)length, RenderingDevice.IndexBufferFormat.Uint32, bytes, false, 0);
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