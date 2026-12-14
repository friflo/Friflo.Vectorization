// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

// file: Buffer.cs
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Godot;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


internal sealed class GodotOffscreenBuffer<T> : SmBuffer<T> where T : unmanaged
{
    internal readonly   RenderingDevice   rd;
    internal readonly   Rid             handle;
    internal readonly   T[]             array;
    private  readonly   bool            isIndexBuffer;
    private  readonly   Memory<T>       memory;

    public   override   Memory<T>       Memory => memory;

    public GodotOffscreenBuffer(RenderingDevice rd, Rid handle, T[] array, bool isIndexBuffer)
    {
        this.rd = rd;
        this.handle = handle;
        this.array = array;
        this.isIndexBuffer = isIndexBuffer;
        memory = new Memory<T>(array);
    }

    public override void Dispose()
    {
        if (rd != null && handle.IsValid) {
            rd.FreeRid(handle);
        }
    }

    public override void Write(int start, int length)
    {
        if (rd == null || !handle.IsValid || length <= 0 || start < 0 || start + length > array.Length) {
            return;
        }

        int elementSize = Unsafe.SizeOf<T>();
        uint offset = (uint)(start * elementSize);
        uint size = (uint)(length * elementSize);
        var bytes = MemoryMarshal.AsBytes(array.AsSpan(start, length));
        rd.BufferUpdate(handle, offset, size, bytes);
    }
}