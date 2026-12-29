// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if false

using System;


// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;

internal sealed class Sdl3Buffer<T> : SmBuffer<T> where T : unmanaged
{
    internal readonly GpuBuffer<T>  native;
    public   override Memory<T>     Memory => native.hostMemory;
    
    public Sdl3Buffer(GpuBuffer<T> buffer) {
        native = buffer;
    }

    public override void Dispose() {
        native.Dispose();
    }
    
    public override void Write(int start, int length) {
        native.In(start, length).Write();
    }
}

#endif