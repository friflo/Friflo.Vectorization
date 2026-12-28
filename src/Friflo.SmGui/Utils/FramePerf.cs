using System;
using System.Diagnostics;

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
        Fps(gui);
        var stats = batch.LastFrameStats;
        
        if (gui.UiType.IsTui()) {
            gui.LabelInt("commands ",       stats.TuiCommands);
            gui.LabelInt("rects    ",       stats.TuiRects);
        } else {
            gui.LabelInt("draws  ",         stats.DrawCalls);
            gui.LabelInt("quads  ",         stats.QuadCount);
        }
        
        gui.Label("allocated bytes", Color32.Teal);
        gui.LabelLong("  render  ",     stats.RenderAlloc);
        gui.LabelLong("  total      ",  memTotalDiff);
        
        gui.LabelDouble("render ms  ",  stats.RenderTime.TotalMilliseconds);
        
        var uiType = gui.UiType;
        if (!uiType.IsWeb()) {
            return;
        }
        gui.LabelDouble("ping     ms  ",stats.RoundTripTime.TotalMilliseconds);
        
        gui.Label(uiType == UiType.WebGui ? "WebSocket bytes" : "WebRTC bytes", Color32.Teal);
        gui.LabelInt("  in    ",        stats.TrafficIn);
        gui.LabelInt("  out  ",         stats.TrafficOut);
        gui.Label("  wire ~20% bytes",  Color32.Teal);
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
    
    public void Fps(Gui gui)
    {
        var batch = gui.Batch;
        if (batch.Timer.Enabled || batch.UiType.IsLocal())
        {
            if (FrameTime.TotalMilliseconds < 200) {
                var fps = windowMs > 0 && historyCount > 0
                    ? historyCount * 1000.0 / windowMs
                    : 1000.0 / FrameTime.TotalMilliseconds;
                gui.LabelInt("fps  ", (int)fps);
            } else {
                gui.LabelDouble("time  ", FrameTime.TotalMilliseconds);        
            }
        } else {
            gui.Label("fps  ---");
        }
    }
}