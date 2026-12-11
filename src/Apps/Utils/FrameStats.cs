using System;
using System.Diagnostics;
using System.Globalization;
using Friflo.SmGui;

// ReSharper disable ConvertToAutoPropertyWithPrivateSetter
namespace Demos.Utils;


public class MyFrameStats
{
    public  TimeSpan        FrameTime => frameTime;
    
    private const float     FpsWindowMs     = 1000;
    private const int       MaxFrameSamples = 10_000;

    private long            frameStart = Stopwatch.GetTimestamp();
    private TimeSpan        frameTime;
    private long            memStart;
    private long            memDiff;
    private readonly float[] frameMsHistory = new float[MaxFrameSamples];
    private int             historyHead;
    private int             historyCount;
    private double          windowMs;


    public void Update()
    {
        var timestamp   = Stopwatch.GetTimestamp();
        frameTime       = Stopwatch.GetElapsedTime(frameStart, timestamp);
        frameStart      = timestamp;

        RecordFrameTime((float)frameTime.TotalMilliseconds);
        
        var mem     = GC.GetAllocatedBytesForCurrentThread();
        memDiff     = mem - memStart;
        memStart    = mem;
    }
    
    private void RecordFrameTime(float dtMs)
    {
        if (historyCount == MaxFrameSamples) {
            windowMs -= frameMsHistory[historyHead];
        } else {
            historyCount++;
        }

        frameMsHistory[historyHead] = dtMs;
        windowMs   += dtMs;
        historyHead = (historyHead + 1) % MaxFrameSamples;

        while (historyCount > 1 && windowMs > FpsWindowMs) {
            var oldestIndex = (historyHead - historyCount + MaxFrameSamples) % MaxFrameSamples;
            var oldestMs = frameMsHistory[oldestIndex];
            if (windowMs - oldestMs < FpsWindowMs) {
                break;
            }
            windowMs -= oldestMs;
            historyCount--;
        }
    }
    
    public ReadOnlySpan<char> AsSpan(SmBatch batch)
    {
        var sb = batch.StringBuilder();
        if (batch.Timer.Enabled || batch.UiType.IsLocal()) {
            if (FrameTime.TotalMilliseconds < 200) {
                var fps = windowMs > 0 && historyCount > 0
                    ? historyCount * 1000.0 / windowMs
                    : 1000.0 / FrameTime.TotalMilliseconds;
                sb.Append("fps: ");
                sb.Append((int)fps);
            } else {
                sb.Append("frame: ");
                sb.Append(CultureInfo.InvariantCulture, $"{FrameTime.TotalMilliseconds,5:F1} ms");
            }
        } else {
            sb.Append("fps: ---");
        }
        sb.Append("  alloc: ");
        sb.Append(batch.LastFrameStats.Allocations);
        sb.Append(" (");
        sb.Append(memDiff);
        sb.Append(')');
        
        // sb.Append(memDiff);
        // sb.Append($"  alloc: {memDiff,3}");   allocate 48 bytes in Wasm AOT
        return sb.Span();
    }
}