// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using Friflo.SmGui.Headless;
using Friflo.SmGui.Raster;
using Friflo.SmGui.Recorder;
using Friflo.SmGui.Session;
using Friflo.SmGui.TUI;
using Hide = System.Diagnostics.DebuggerHiddenAttribute;

// ReSharper disable ReplaceSliceWithRangeIndexer
// ReSharper disable InlineTemporaryVariable
// ReSharper disable InvertIf
// ReSharper disable ConvertIfStatementToReturnStatement
// ReSharper disable InconsistentNaming
// ReSharper disable PrivateFieldCanBeConvertedToLocalVariable
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui;


/// <summary>
/// Provides <see cref="SmDraw"/> for low-level geometry drawing and <see cref="Gui"/> for high-level widgets and interaction.<br/>
/// Stores vertex/index buffers and sorts draw commands for backend rendering.
/// </summary>
/// <remarks>
/// <para>
/// <b>Lifecycle &amp; Architecture:</b><br/>
/// The frame lifecycle - <see cref="LocalHost.NewFrame"/> and <see cref="LocalHost.AddEvent"/> - is owned by the <see cref="GuiHost"/>,
/// which can manage one or multiple <see cref="SmBatch"/> instances.<br/>
/// <see cref="SmDraw"/> and <see cref="Gui"/> operate directly on <see cref="SmBatch"/> with zero memory allocations.
/// </para>
/// <br/>
/// <b>Core Architecture &amp; Data Flow</b>
/// <code>
///     ┌─────────────────────────────────────────────────────────────────────────────┐
///     │                                  Gui                                        │
///     ├─────────────────┬─────────────────┬────────────────────┬────────────────────┤
///     │   Gui - Input   │  Gui - Layout   │   Gui - Widgets    │    Gui - Styles    │
///     │ (Mouse, Keys)   │ (Scopes, Pushes)│ (Button, Slider..) │ (Colors, Paddings) │
///     └─────────────────┴────────┬────────┴────────────────────┴────────────────────┘
///                                │
///                                ▼ (one-way access: Gui uses SmDraw)
///     ┌─────────────────────────────────────────────────────────────────────────────┐
///     │                                SmDraw                                       │
///     ├───────────────────────────────────┬─────────────────────────────────────────┤
///     │          SmDraw - Draw            │             SmDraw - States             │
///     │ (Fill, Stroke, Sprite, Quad, Text)│ (Push/Pop Scissor, Transform, ZIndex)   │
///     └───────────────────────────────────┴─────────────────────────────────────────┘
/// </code>
/// </remarks>
public abstract partial class SmBatch : IDisposable
{
#region public
    public              ReadOnlySpan<DrawCommand>   DrawList        => new(drawList, 0, drawCommands.Count);
    public              int                         DrawListCount   => drawCommands.Count;
    public              Span<Vertex2D>              Vertices        => vertexBuffer.Span.Slice(0, vertexCount);
    public              ClientAction                Action          => host.clientAction;
    public              SessionTimer                Timer           => sessionTimer;
    public              UiType                      UiType          { get; init; }
    public     readonly SessionId                   SessionId;
    public ref readonly FrameStats                  LastFrameStats  => ref frameStats;
    
    public     override string                      ToString()  => UiType.ToString();
    
    public const        int                         DefaultVertexCount = 4000; // 1000 quads 

#endregion

#region protected
    protected           SmBuffer<Vertex2D>  gpuVertexBuffer;
    protected           SmBuffer<uint>      gpuIndexBuffer;
    protected internal  Vector2             viewport;
    protected           Color32             background;
#endregion

#region private / internal
    private             SmGuiBackend?       guiBackend;
    private             DrawCommand[]       drawList        = [];
    private   readonly  List<DrawCommand>   drawCommands 	= [];
    internal  readonly  List<CmdSegment>    commandSegments = [];
    internal            Memory<Vertex2D>    vertexBuffer;
    internal            int                 vertexBufferLength;
    
    internal  readonly  Stack<RectVector2>  scissorStack        = [];
    internal  readonly  Stack<Matrix4x4>    transformStack      = [];
    internal  readonly  Stack<ZIndex>       zIndexStack         = [];
    internal  readonly  Stack<SamplerFilter>samplerFilterStack  = [];
    private   readonly  StringBuilder       stringBuilder       = new(512,512); // => first chunk: 512 chars
    internal  readonly  GuiState            guiState            = new();
    internal            SmSession?          session;
    private   readonly  int                 uiThreadId;
    internal            FrameStats          frameStats          = new();
    
    internal  readonly  SessionTimer        sessionTimer;

    // --- replay
    internal            GuiRecorder?        recorder; // gui recording requires a session
    
    internal            int                 beginWidth;
    internal            int                 beginHeight;

    // --- resources owned by DrawModule
    internal readonly   GuiHost             host;
    internal readonly   GuiInput            input;
    internal readonly   SmFont              backendDefaultFont;
    internal readonly   TuiBatch?           tui;
    internal            SmFont              currentFont;
    internal            SmTexture           currentFontTexture;
    //
    internal            Vector2             terminalPixelSize  = new(1, 1);
    private  readonly   IGuiAssets          rasterAssets;
    private             RasterBatch?        rasterBatch;
    internal readonly   bool                isRasterBatch;
    internal            RasterBatch         AsRasterBatch { [Hide] get => (RasterBatch)this; }

    // --- SmDraw - state
    internal            IFormatProvider     formatProvider;
    internal            Matrix4x4           defaultOrtho;
    internal            Matrix4x4           currentTransform;
    internal            BlendState          currentBlendState;
    internal            SamplerFilter       currentSamplerFilter;
    internal            RectVector2         currentScissor;
    internal            RectVector2         paddedScissor;
    /// Should be near <see cref="paddedScissor"/>. Same as <see cref="GuiInput.layoutOffset"/>.
    internal            Vector2             layoutOffset;
    internal            bool                sortZIndex;
    internal            ZIndex              currentZIndex;
    internal            int                 currentSequence;
    internal            Matrix4x4           projection;
    private             int                 vertexStart;                // start of next Draw()
    internal            int                 vertexCount;
    internal            SmTexture           currentTexture;
    
    internal void Reset() {
        // Goal: Clear references of heavy instances. User may store a SmBatch reference which prevents GC collecting them.
        session = null;
    }
    
    protected SmBatch(SessionId sessionId, SmGuiBackend backend, GuiHost host, SessionTimer? timer)
        : this(sessionId, backend, host, 4, timer)
    {
        isRasterBatch = true;
    }

    protected SmBatch(SessionId sessionId, SmGuiBackend backend, GuiHost host, int maxVertices, SessionTimer? timer)
    {
        SessionId       = sessionId;
        formatProvider  = CultureInfo.InvariantCulture;
        this.host       = host;
        input           = host.input;
        uiThreadId      = Environment.CurrentManagedThreadId;
        sessionTimer    = timer ?? new SessionTimer(); // create Noop timer for all non session related batches
        if (this is TuiBatch typeTuiBatch) {
            tui = typeTuiBatch;
        }
        // --- create vertex & index buffer - to draw quads
        guiBackend          = backend;
        gpuVertexBuffer     = backend.CreateVertexBuffer(maxVertices);
        vertexBuffer        = gpuVertexBuffer.Memory;
        vertexBufferLength  = vertexBuffer.Length;

        // generate quad indexes only once
        gpuIndexBuffer  = CreateIndexBuffer(backend, maxVertices / 4 * 6);
        
        backendDefaultFont      = backend.DefaultFont;
        currentFont             = backend.DefaultFont;
        currentFontTexture      = backend.DefaultFont.texture;
        
        rasterAssets            = backend.Assets;
    }
    
    private static SmBuffer<uint> CreateIndexBuffer(SmGuiBackend backend, int count)
    {
        var indexBuffer = backend.CreateIndexBuffer(count);
        var indices =  indexBuffer.Memory.Span;
        for (int i = 0, v = 0; i < indices.Length; i += 6, v += 4)
        {
            indices[i + 0] = (uint)(v + 0);
            indices[i + 1] = (uint)(v + 1);
            indices[i + 2] = (uint)(v + 2);
            indices[i + 3] = (uint)(v + 2);
            indices[i + 4] = (uint)(v + 3);
            indices[i + 5] = (uint)(v + 0);
        }
        indexBuffer.Write(0, count);
        return indexBuffer;
    }
    
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void ResizeBuffers(int count)
    {
        var backend         = guiBackend ?? throw new ObjectDisposedException(nameof(SmBatch));
        int newLength       = Math.Max(vertexBufferLength + count, 2 * vertexBufferLength);
        var newVertexBuffer = backend.CreateVertexBuffer(newLength);
        gpuVertexBuffer.Memory.CopyTo(newVertexBuffer.Memory);
        
        vertexBuffer        = newVertexBuffer.Memory;
        vertexBufferLength  = vertexBuffer.Length;
        gpuVertexBuffer.Dispose();
        gpuVertexBuffer     = newVertexBuffer;

        // generate quad indexes only once
        gpuIndexBuffer.Dispose();
        gpuIndexBuffer  = CreateIndexBuffer(backend, newLength / 4 * 6);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public StringBuilder StringBuilder()
    {
        stringBuilder.Clear();
        return stringBuilder;
    }
    
    internal void SetScissor(RectVector2 scissor) {
        currentScissor = scissor;
        var lineHeight = currentFont.lineHeight;
        paddedScissor  = new RectVector2(scissor.pos - new Vector2(lineHeight), scissor.size + new Vector2(2 * lineHeight));
    }
#endregion


#region public
    protected internal abstract void InitBatch();
    
    public virtual void Dispose()
    {
        guiBackend = null;
        gpuVertexBuffer.Dispose();
        gpuIndexBuffer.Dispose();
    }
    
    public void SetFont(SmFont font) {
        currentFont         = font;
        currentFontTexture  = font.texture;
    }
    
    public void SetFontDefault() => SetFont(backendDefaultFont);
    
    public void SetFormatProvider(IFormatProvider provider) => formatProvider = provider;
    
    /// <summary> Enables incremental frame rendering during step-by-step debugging sessions. </summary>
    /// <remarks>
    /// When enabled and a debugger is attached, the TUI renders the live UI state
    /// incrementally up to the current point of code execution.
    /// </remarks>
    public bool EnableStepRendering {
        get => recorder != null;
        set {
            if (!value) {
                recorder = null;
                return;
            }
            // case: true
            if (recorder != null) {
                return;
            }
            if (session == null || !Debugger.IsAttached) {
                return;
            }
            var replay = session.CreateReplay();
            if (replay != null) {
                recorder ??= new GuiRecorder(this, replay);
            }
        }
    }
    
    public SmDraw BeginTextureDraw(SmTexture texture, Color32 color)
    {
        if (this is GuiBatch) {
            var draw = new SmDraw(this);
            var cursor = guiState.window.Cursor;
            var translate = Matrix4x4.CreateTranslation(new Vector3(cursor.X, cursor.Y, 0));
            draw.PushTransform(currentTransform * translate);
            return draw;
        }
        var batch = rasterBatch ??= CreateTextureBatch(texture);
        batch.sixel.Clear(color);
        return batch.BeginDraw(batch.sixel.width, batch.sixel.height);
    }
    
    [MethodImpl(MethodImplOptions.NoInlining)]
    private RasterBatch CreateTextureBatch(SmTexture texture)
    {
        if (texture.IsNull) throw new ArgumentNullException(nameof(texture));
        var backend = new CpuBackend("Raster", rasterAssets);
        var guiHost = new GuiHost();
        return new RasterBatch(SessionId, backend, guiHost, texture, sessionTimer);
    }
    
    public void EndTextureDraw()
    {
        if (this is GuiBatch) {
            var draw = new SmDraw(this);
            draw.PopTransform();
        }
    }
    
    public Gui BeginGui(int width, int height)
    {
        var draw = BeginDraw(width, height);
        return new Gui(draw, this);
    }
    
    [MethodImpl(MethodImplOptions.NoInlining)]
    private InvalidOperationException InvalidThreadException()
    {
        var msg = $"Expect call from thread the batch was created. expect: {uiThreadId}  was; {Environment.CurrentManagedThreadId}";
        return new InvalidOperationException(msg);
    }
    
    public SmDraw BeginDraw(int width, int height)
    {
        if (uiThreadId != Environment.CurrentManagedThreadId) throw InvalidThreadException();
        // reset batcher state
        /* if (defaultFontTexture.IsDisposed) {    // TODO IM_TEX
            SetFontDefault();
        } */
        beginWidth          = width;
        beginHeight         = height;
        recorder?.Reset();
        tui?.TuiReset();
        guiState.Reset();
        currentTexture      = currentFontTexture;
        vertexStart         = 0;
        vertexCount         = 0;
        currentSamplerFilter= SamplerFilter.Linear;
        currentTransform    = Matrix4x4.Identity;
        currentBlendState   = BlendState.Alpha;
        SetScissor(new RectVector2(Vector2.Zero, new Vector2(width, height)));
        layoutOffset        = input.layoutOffset;
        sortZIndex          = false;
        currentZIndex       = default;
        currentSequence     = 0;

        drawCommands.Clear();
        scissorStack.Clear();
        transformStack.Clear();
        zIndexStack.Clear();
        samplerFilterStack.Clear();
        
        var draw = new SmDraw(this);
        draw.SetViewport(width, height);
        if (background != default) {
            draw.FillRect(default,  new Vector2(width, height), background);
        }
        return draw;
    }
    
    public void Flush()
    {
        if (tui != null) {
            tui.FlushRects();
            return;
        }
        int pendingVertices = vertexCount - vertexStart;
        if (pendingVertices <= 0) {
            return;
        }

        int pendingQuads = pendingVertices / 4;

        var vertexView  = new MemoryView(vertexStart, pendingVertices);
        var indexView   = new MemoryView(0, pendingQuads * 6);
        vertexStart = vertexCount;

        // Batch.Draw(pass, config, bat.uniforms, texture, bat.currentSampler, vertexView, indexView);
        
        drawCommands.Add(new DrawCommand(
            zIndex:         currentZIndex.value,
            sequence:       currentSequence++, 
            texture:        currentTexture,
            vertexView:     vertexView,
            indexView:      indexView,
            blendState:     currentBlendState,
            projection:     projection,
            samplerFilter:  currentSamplerFilter,
            scissor:        currentScissor
        ));
    }
    
    protected void EndBatch()
    {
        Flush();
        if (vertexCount == 0) {
            return;
        }
        // Upload vertexBuffer with a single wgpu call
        gpuVertexBuffer.Write(0, vertexCount);

        var target   = drawList;
        var commands = drawCommands;
        if (target.Length < commands.Count) {
            target = drawList = new DrawCommand[commands.Count];
        }
        if (sortZIndex)
        {
            var segments = commandSegments;
            segments.Clear();
            SortCommands(commands, segments);
            int index = 0;
            foreach (var segment in segments) {
                for (int n = 0; n < segment.length; n++) {
                    target[index++] = commands[segment.index + n];
                }
            }
        } else {
            commands.CopyTo(target);
        }
    }
    
    private static void SortCommands(List<DrawCommand> commands, List<CmdSegment> segments)
    {
        // commands.Sort((a, b) => (a.zIndex, a.sequence).CompareTo((b.zIndex, b.sequence)));
        
        // Run-Length optimization - of commented Sort() above
        var command_0   = commands[0];
        var zIndex      = command_0.zIndex;
        var segment     = new CmdSegment { zIndex = zIndex, sequence = command_0.sequence, index = 0, length = 1 };
        
        for (int n = 1; n < commands.Count; n++)
        {
            var cmd = commands[n];
            if (zIndex == cmd.zIndex) {
                segment.length++;
                continue;
            }
            segments.Add(segment);
            zIndex              = cmd.zIndex;
            segment.zIndex      = zIndex;
            segment.sequence    = cmd.sequence;
            segment.index       = n;
            segment.length      = 1;
        }
        segments.Add(segment);
        
        segments.Sort(static (a, b) => (a.zIndex, a.sequence).CompareTo((b.zIndex, b.sequence)));
    }
#endregion
}
