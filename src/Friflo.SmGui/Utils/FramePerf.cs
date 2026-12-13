using System;
using System.Diagnostics;
using System.Globalization;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui;

public class FramePerf
{
    public  TimeSpan            FrameTime => frameTime;
    public  bool                Show { get => show; set => show = value; }
    
    private const float         FpsWindowMs     = 1000;
    private const int           MaxFrameSamples = 10_000;

    private bool                show;
    private long                frameStart = Stopwatch.GetTimestamp();
    private TimeSpan            frameTime;
    private long                memStart;
    private long                memTotalDiff;
    private readonly float[]    frameMsHistory = new float[MaxFrameSamples];
    private int                 historyHead;
    private int                 historyCount;
    private double              windowMs;

    public FramePerf(bool show = false) {
        this.show = show;
    } 

    public void Render(Gui gui)
    {
        var timestamp   = Stopwatch.GetTimestamp();
        frameTime       = Stopwatch.GetElapsedTime(frameStart, timestamp);
        frameStart      = timestamp;

        RecordFrameTime((float)frameTime.TotalMilliseconds);
        
        var mem         = GC.GetAllocatedBytesForCurrentThread();
        memTotalDiff    = mem - memStart;
        memStart        = mem;
        
        gui.Checkbox("Show", ref show);
        if (!Show) {
            return;
        }
        var batch = gui.Batch;
        gui.Label(FpsSpan(batch));
        
        gui.Label(LongSpan(batch, "draws  ",        batch.LastFrameStats.DrawCalls));
        gui.Label(LongSpan(batch, "quads  ",        batch.LastFrameStats.QuadCount));
        
        gui.Label("allocated bytes", Color32.Teal);
        gui.Label(LongSpan(batch, "  render  ",     batch.LastFrameStats.RenderAlloc));
        gui.Label(LongSpan(batch, "  total      ",  memTotalDiff));
        
        gui.Label(FloatSpan(batch, "render ms  ",   (float)batch.LastFrameStats.RenderTime.TotalMilliseconds, "F3"));
        
        var uiType = gui.UiType;
        if (!uiType.IsWeb()) {
            return;
        }
        gui.Label(FloatSpan(batch, "ping     ms  ", (float)batch.LastFrameStats.RoundTripTime.TotalMilliseconds, "F3"));
        
        gui.Label(uiType == UiType.WebGui ? "WebSocket raw" : "WebRTC raw", Color32.Teal);
        gui.Label(LongSpan(batch, "  in    ",       batch.LastFrameStats.TrafficIn));
        gui.Label(LongSpan(batch, "  out  ",        batch.LastFrameStats.TrafficOut));
        gui.Label("  wire ~20% of raw", Color32.Teal);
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
    
    public ReadOnlySpan<char> FpsSpan(SmBatch batch)
    {
        var sb = batch.StringBuilder();
        if (batch.Timer.Enabled || batch.UiType.IsLocal()) {
            if (FrameTime.TotalMilliseconds < 200) {
                var fps = windowMs > 0 && historyCount > 0
                    ? historyCount * 1000.0 / windowMs
                    : 1000.0 / FrameTime.TotalMilliseconds;
                sb.Append("fps  ");
                sb.Append((int)fps);
            } else {
                sb.Append("time ");
                sb.Append(CultureInfo.InvariantCulture, $"{FrameTime.TotalMilliseconds,5:F1} ms");
            }
        } else {
            sb.Append("fps  ---");
        }
        return sb.Span();
    }
    
    public static ReadOnlySpan<char> LongSpan(SmBatch batch, ReadOnlySpan<char> label, long bytes)
    {
        var sb = batch.StringBuilder();
        sb.Append(label);
        sb.Append(bytes);
        // sb.Append(memDiff);
        // sb.Append($"  alloc: {memDiff,3}");   allocate 48 bytes in Wasm AOT
        return sb.Span();
    }
    
    public static ReadOnlySpan<char> FloatSpan(SmBatch batch, ReadOnlySpan<char> label, float value, ReadOnlySpan<char> format)
    {
        var sb = batch.StringBuilder();
        sb.Append(label);
        sb.AppendFloat(value, format, CultureInfo.InvariantCulture);
        // sb.Append(CultureInfo.InvariantCulture, $"{value:F3}"); // allocates in Wasm AOT
        return sb.Span();
    }
}