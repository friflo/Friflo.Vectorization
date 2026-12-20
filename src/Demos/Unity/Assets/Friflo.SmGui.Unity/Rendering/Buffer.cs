// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

// file: Buffer.cs
using System;
using System.Runtime.CompilerServices;
using UnityEngine;

// ReSharper disable ConvertToAutoProperty
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


internal sealed class UnityOffscreenBuffer<T> : SmBuffer<T> where T : unmanaged
{
    internal readonly   GraphicsBuffer  buffer;
    private  readonly   T[]             array;
    private  readonly   Memory<T>       memory;

    public   override   Memory<T>       Memory => memory;

    public UnityOffscreenBuffer(UnityGuiBackend backend, int length, bool isVertexBuffer)
    {
        _ = backend;
        int stride = Unsafe.SizeOf<T>();
        array      = new T[length];
        memory     = new Memory<T>(array);

        var target = isVertexBuffer
            ? GraphicsBuffer.Target.Structured
            : GraphicsBuffer.Target.Index;
        buffer = new GraphicsBuffer(target, length, stride);
    }

    public override void Dispose()
    {
        buffer.Dispose();
    }

    public override void Write(int start, int length)
    {
        if (length <= 0 || start < 0 || start + length > array.Length) {
            return;
        }

        // Upload only the modified slice without allocating temporary arrays.
        buffer.SetData(array, start, start, length);
    }
}