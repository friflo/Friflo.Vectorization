// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

// ReSharper disable EmptyConstructor
// ReSharper disable ReplaceWithFieldKeyword
// ReSharper disable ConvertToAutoProperty
// ReSharper disable MergeIntoPattern
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global
// ReSharper disable MemberCanBeProtected.Global
// ReSharper disable InconsistentNaming
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


// backend:  https://unity.com
[RequireComponent(typeof(RectTransform))]
[DisallowMultipleComponent]
[Icon("Assets/Friflo.SmGui.Unity/Editor/Icons/friflo.png")]
public sealed class SmGuiControl : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerMoveHandler,
    IScrollHandler,
    ISelectHandler,
    IDeselectHandler
{
    public enum PresentationMode { OverlayHud, WorldCanvas }

    [SerializeField] public     Color               ClearColor  = new(0f, 0f, 0f, 1f);
    [SerializeField] public     PresentationMode    Mode        = PresentationMode.OverlayHud;
    [SerializeField] private    RawImage?           outputImage;
    
    public          UnityGuiBackend     Backend {
                                            get => guiBackend ??= CreateDefaultBackend();
                                            set => guiBackend = value;
                                        }
    public          SmGuiApp?           App {
                                            get => app;
                                            set { app = value; appAssigned = true; }
                                        }
    public static   bool                IsPlayer => Application.isPlaying;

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
    private         RectTransform?      rectTransform;

    private UnityGuiBackend CreateDefaultBackend()
    {
        var backend = new UnityGuiBackend(SmGuiSettings.DefaultGuiAssets, SmGuiSettings.GetPipeline());
        return backend;
    }

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        outputImage ??= GetComponent<RawImage>();
        
        // Keep vertex colors in gamma space for custom UI shader conversion.
        //  if (TryGetComponent<Canvas>(out var canvas)) {
        //      canvas.vertexColorAlwaysGammaSpace = true;   // todo check this
        //  }
    }

    private void OnDestroy()
    {
        cmdBuf?.Release();
        cmdBuf = null;
        App?.Shutdown();
        App = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
    }

    private void Update()
    {
        using var stats = new FrameStatsScope(batch);

        int renderWidth  = GetTargetWidth();
        int renderHeight = GetTargetHeight();

        var backend = Backend;
        if (!backend.pipeline.IsDisposed) {
            batch ??= Backend.CreateBatch();
            backend.NewFrame();
            if (isFocused) {
                // Forward keyboard input only while this UI control has focus.
                ForwardKeyboardInput(backend);
            }
            if (app == null && !appAssigned) {
                app = new DefaultGuiApp(Backend);
            }
            app?.RenderApp(batch, renderWidth, renderHeight);

            cmdBuf ??= new CommandBuffer { name = "SmGui" };
            cmdBuf.Clear();
            batch.DrawCommandList(cmdBuf, renderWidth, renderHeight, ClearColor);
            Graphics.ExecuteCommandBuffer(cmdBuf);

            UpdateOutputState(renderWidth, renderHeight);
            if (receivedMouseInput) {
                receivedMouseInput = false;
            }
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        EventSystem.current?.SetSelectedGameObject(gameObject);
        isFocused = true;
        ForwardPointer(eventData, isDown: true, isUp: false);
    }

    public void OnPointerUp(PointerEventData eventData) => ForwardPointer(eventData, isDown: false, isUp: true);

    public void OnPointerMove(PointerEventData eventData) => ForwardPointer(eventData, isDown: false, isUp: false);

    public void OnScroll(PointerEventData eventData)
    {
        receivedMouseInput = true;
        // Forward wheel delta to backend input state here.
    }

    public void OnSelect(BaseEventData eventData) => isFocused = true;

    public void OnDeselect(BaseEventData eventData) => isFocused = false;

    private void ForwardPointer(PointerEventData eventData, bool isDown, bool isUp)
    {
        if (rectTransform == null || !TryGetLocalUv(eventData, out var uv)) {
            return;
        }
        receivedMouseInput = true;
        // Map normalized UV to SmGui surface coordinates and feed backend pointer state.
        _ = (uv, isDown, isUp);
    }

    private bool TryGetLocalUv(PointerEventData eventData, out Vector2 uv)
    {
        uv = default;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform!, eventData.position, eventData.pressEventCamera, out var local)) {
            return false;
        }
        var rect = rectTransform!.rect;
        if (rect.width <= 0f || rect.height <= 0f) {
            return false;
        }
        uv = new Vector2(
            (local.x - rect.xMin) / rect.width,
            (local.y - rect.yMin) / rect.height);
        return true;
    }

    private void ForwardKeyboardInput(UnityGuiBackend backend)
    {
        // Feed Input.inputString / KeyCode transitions into backend here.
        _ = backend;
    }

    private int GetTargetWidth()
    {
        if (Mode == PresentationMode.WorldCanvas && rectTransform != null && rectTransform.rect.width > 1f) {
            return Mathf.RoundToInt(rectTransform.rect.width);
        }
        return Screen.width;
    }

    private int GetTargetHeight()
    {
        if (Mode == PresentationMode.WorldCanvas && rectTransform != null && rectTransform.rect.height > 1f) {
            return Mathf.RoundToInt(rectTransform.rect.height);
        }
        return Screen.height;
    }

    private void UpdateOutputState(int width, int height)
    {
        if (batch == null || batch.OutputTexture == null || width <= 0 || height <= 0) {
            lastWidth = 0;
            lastHeight = 0;
            if (outputImage != null) { outputImage.texture = null; }
            return;
        }

        var tex = batch.OutputTexture;
        bool sizeChanged = lastWidth != width || lastHeight != height;
        if (sizeChanged || lastTexture != tex || !Application.isPlaying) {
            lastWidth   = width;
            lastHeight  = height;
            lastTexture = tex;
            if (outputImage != null) {
                outputImage.texture = tex;
                // Flip UV if the offscreen RT is upside down relative to uGUI.
                outputImage.uvRect = new Rect(0f, 1f, 1f, -1f);
            }
        }
    }
}