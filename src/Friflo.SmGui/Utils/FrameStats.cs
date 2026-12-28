// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Diagnostics;
using System;
using Friflo.SmGui.TUI;

// ReSharper disable InconsistentNaming
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui;


public struct FrameStats
{
    /// <summary> Return the memory allocated in the last frame </summary>
    /// <remarks>
    /// returns -1 if allocation measurement is not set up by the backend.<br/>
    /// The first line of the method that calls <c>batch.DrawCommandList(device, 0, 0, width, height)</c> <br/>
    /// should be  <c> using var stats = new FrameStatsScope(batch); </c>
    /// </remarks>
    public long     RenderAlloc   = -1; //  bytes 8
    public TimeSpan RenderTime;         //  bytes 8
    public TimeSpan RoundTripTime;      //  bytes 8
    public int      DrawCalls;          //  bytes 4
    public int      QuadCount;          //  bytes 4
    public int      TrafficIn;          //  bytes 4
    public int      TrafficOut;         //  bytes 4
    // --- TUI
    public int      TuiCommands;        //  bytes 4
    public int      TuiRects;           //  bytes 4
    public int      TuiCells;           //  bytes 4
    

    public override string ToString() =>  $"RenderTime: {RenderTime.TotalMicroseconds}  Allocations: {RenderAlloc}";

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

    public void Dispose()
    {
        var localBatch = batch;
        if (localBatch == null) return;
        ref var frameStats =  ref localBatch.frameStats;
        frameStats.RenderAlloc  = GC.GetAllocatedBytesForCurrentThread() - startMem;
        frameStats.RenderTime   = Stopwatch.GetElapsedTime(startTime);
        frameStats.DrawCalls    = localBatch.DrawListCount;
        frameStats.QuadCount    = localBatch.vertexCount / 4;
        //
        if (localBatch is TuiBatch tuiBatch) {
            frameStats.TuiCommands  = tuiBatch.TuiCommandCount;
            frameStats.TuiRects     = tuiBatch.TuiRectCount;
            frameStats.TuiCells     = tuiBatch.TuiCellCount;
        }
    }
}