// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Diagnostics;
using System;

// ReSharper disable InconsistentNaming
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui;


public struct FrameStats
{
    public long     Allocations   = -1;
    public TimeSpan RenderTime;
    public TimeSpan RoundTripTime;

    public override string ToString() =>  $"RenderTime: {RenderTime.TotalMicroseconds}  Allocations: {Allocations}";

    public FrameStats() { }
}

public readonly ref struct FrameStatsScope
{
    private readonly    SmBatch?    batch;
    private readonly    long        startMem;
    private readonly    long        startTime;

    // ReSharper disable once ConvertToPrimaryConstructor
    public FrameStatsScope(SmBatch? batch)
    {
        this.batch  = batch;
        startMem    = GC.GetAllocatedBytesForCurrentThread();
        startTime   = Stopwatch.GetTimestamp();
        
    }

    public void Dispose() {
        batch?.frameStats.Allocations   = GC.GetAllocatedBytesForCurrentThread() - startMem;
        batch?.frameStats.RenderTime    = Stopwatch.GetElapsedTime(startTime);
    }
}