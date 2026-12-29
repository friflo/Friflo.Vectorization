// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

// ReSharper disable ConvertConstructorToMemberInitializers
// ReSharper disable Unity.PerformanceCriticalCodeInvocation
// ReSharper disable MergeIntoPattern
// ReSharper disable InconsistentNaming
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


// backend:  https://unity.com
[DisallowMultipleComponent]
[ExecuteAlways]
[Icon("Assets/Friflo.SmGui.Unity/Editor/Icons/friflo.png")]
[AddComponentMenu("SmGui/Sm Gui Host")]  // removes also (Script) suffix in Inspector
public sealed partial class SmGuiHost : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerMoveHandler,
    IScrollHandler,
    ISelectHandler,
    IDeselectHandler
{
    /// <summary> Selects how pointer, keyboard, and motion input is routed into <see cref="SmGuiHost"/>. </summary>
    public enum InputMode
    {
        /// <summary>
        /// Captures mouse and key events using <see cref="UnityEngine.InputSystem"/> if <c>ENABLE_INPUT_SYSTEM</c> is defined.<br/>
        /// Otherwise, by using <see cref="UnityEngine.Input"/>. 
        /// </summary>
        OnGUI       = 0,
        /// <summary> Routes input through the scene <see cref="EventSystem"/> and pointer/selection handler interfaces. </summary>
        EventSystem = 1
    }
    
    [SerializeField] public     Color       ClearColor  = new(0f, 0f, 0f, 0.5f); // semi transparent  
    [SerializeField] internal   Vector2Int  canvasSize  = new(3840, 2160);
    [SerializeField] internal   bool        offscreen   = true;
    [SerializeField] private    RawImage?   outputImage;
    
    public          UnityGuiBackend     Backend {
                                            get => guiBackend ??= new UnityGuiBackend();
                                            set => guiBackend = value;
                                        }
    public          SmGuiApp?           App {
                                            get => app;
                                            set => SetApp(value);
                                        }
    public readonly LocalHost           LocalHost;
    public          bool                IsPlayer => Application.isPlaying;

    private         UnityGuiBackend?    guiBackend;
    private         UnityBatch?         batch;
    private         SmGuiApp?           app;
    private         bool                appAssigned;
    private         int                 lastWidth;
    private         int                 lastHeight;
    private         Texture?            lastTexture;
    private         bool                receivedMouseInput;
    private         bool                isFocused;
    private         CommandBuffer?      cmdBuf;
    internal        RectTransform?      rectTransform;
    private         UnityInputMouse?    inputMouse;
    private         Canvas?             canvas;
    internal        bool                HasCommandsToDraw => !offscreen;

    public SmGuiHost() {
        LocalHost = new LocalHost {
            RuntimeEventHandler = new UnityEventHandler()
        };
    }
        
    private void Awake()
    {
        EnsureCoreStackInEditor();
        inputMouse = new UnityInputMouse(this);
        rectTransform   = GetComponent<RectTransform>();
        outputImage   ??= GetComponent<RawImage>();
        canvas          = GetComponent<Canvas>();
        CaptureWorldPose();
        SmGuiRenderFeature.AddHost(this);
        useGUILayout = false; // Prevent allocation by OnGUI() method

        
        // Keep vertex colors in gamma space for custom UI shader conversion.
        //  if (TryGetComponent<Canvas>(out var canvas)) {
        //      canvas.vertexColorAlwaysGammaSpace = true;   // todo check this
        //  }
    }
    
    private void SetApp(SmGuiApp? value)
    {
        app         = value;
        appAssigned = true;
        LocalHost?.SetClientActions(new UnityClientAction(this));
        var config = value?.SessionLoop.Config;
        if (config == null || !Application.isPlaying) {
            return;
        }
        if (config.WebRtcApp.Enabled || config.WebApp.Enabled) {
            // Process WebSocket / WebRTC messages even the Application is minimized or not in foreground
            Application.runInBackground = true;
        }
    }

    private void EnsureCoreStackInEditor()
    {
        if (Application.isPlaying)
            return;
#if UNITY_EDITOR
        if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;
        // Keep data flow order: Canvas -> CanvasRenderer -> RawImage (optional GraphicRaycaster).
        if (!TryGetComponent<RectTransform>(out _)) {
            // Set initial WorldSpace bounds to match a 10x10 ground reference.
            var restTrans = Undo.AddComponent<RectTransform>(gameObject);
            restTrans.sizeDelta = new Vector2(19.2f, 10.8f); // same aspect ratio as default canvasSize 
            restTrans.anchoredPosition = new Vector2(restTrans.anchoredPosition.x, 5f);
        }
        
        if (!TryGetComponent<Canvas>(out _))
            Undo.AddComponent<Canvas>(gameObject);
        
        if (!TryGetComponent<GraphicRaycaster>(out _))
            Undo.AddComponent<GraphicRaycaster>(gameObject);

        if (offscreen) {
            if (!TryGetComponent<CanvasRenderer>(out _))
                Undo.AddComponent<CanvasRenderer>(gameObject);

            if (!TryGetComponent<RawImage>(out _))
                Undo.AddComponent<RawImage>(gameObject);
        } else {
            if (TryGetComponent<RawImage>(out var rawImage))
                Undo.DestroyObjectImmediate(rawImage);

            if (TryGetComponent<CanvasRenderer>(out var canvasRenderer))
                Undo.DestroyObjectImmediate(canvasRenderer);
        }
#endif
    }

    private void OnDestroy()
    {
        SmGuiRenderFeature.RemoveHost(this);
        
        FreeOffscreenTarget();
        cmdBuf?.Release();
        cmdBuf = null;
        App?.Shutdown();
        app = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
    }

    private void Update()
    {
        if (inputMode == InputMode.OnGUI) {
            HandleMouseMove();
        }
        SyncWorldPose();
        
        if (!offscreen) {
            return;
        }
        
        cmdBuf ??= new CommandBuffer { name = "SmGui" };
        cmdBuf.Clear();
        
        var size = GetTargetSize();
        
        if (!EnsureOffscreenTarget(size.x, size.y)) {
            return;
        }
        cmdBuf.SetRenderTarget(outputTexture);
        cmdBuf.ClearRenderTarget(RTClearFlags.Color, ClearColor, 1f, 0);
        
        var drawContext = new DrawContext(size); // flipY = false; // SystemInfo.graphicsUVStartsAtTop;
        Render(cmdBuf, drawContext);
        
        Graphics.ExecuteCommandBuffer(cmdBuf);

        UpdateOutputState(size.x, size.y);
    }
    
    internal void Render(CommandBuffer cmd, in DrawContext cx)
    {
        using var stats = new FrameStatsScope(batch);

        int renderWidth  = cx.viewport.x;
        int renderHeight = cx.viewport.y;

        var backend = Backend;
        if (backend.pipeline.IsDisposed) {
            return;
        }
        var host = LocalHost;
        if (host == null) {
            return;
        }
        if (app == null && !appAssigned) {
            app = new DefaultGuiApp(new GuiContext(Backend, host));
        }
        batch ??= Backend.CreateBatch(host, SmBatch.DefaultVertexCount);
        host.NewFrame();
        if (isFocused) {
            // Forward keyboard input only while this UI component has focus.
            ForwardKeyboardInput(backend);
        }

        var background = cx.isDirectWorldSpace ? ClearColor.AsColor32() : default;
        batch.SetBackground(background);
        
        app?.RenderApp(batch, renderWidth, renderHeight);
        inputMouse?.SetMouseCursor(host);

        batch.DrawCommandList(cmd, cx);

        if (receivedMouseInput) {
            receivedMouseInput = false;
        }
    }
    

    internal Canvas? GetCanvas() {
        return canvas;
    }

    private Vector2Int GetTargetSize()
    {
        var can = GetCanvas();
        if (can != null && can.renderMode == RenderMode.WorldSpace) {
            return new Vector2Int(Mathf.Max(1, canvasSize.x), Mathf.Max(1, canvasSize.y));
        }
        return new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
    }
}