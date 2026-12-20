using Friflo.SmGui.Godot;
using UnityEngine;
using UnityEngine.Rendering;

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
// [ExecuteAlways]
public sealed class SmGuiControl : MonoBehaviour
{
    [SerializeField] public Color           ClearColor          = new(0f, 0f, 0f, 1f);
             public UnityGuiBackend   Backend {
                                            get => guiBackend ??= CreateDefaultBackend();
                                            set => guiBackend = value;
                                        }
             public SmGuiApp?         App {
                                            get => app;
                                            set { app = value; appAssigned = true; }
                                        }
             public static bool       IsPlayer => Application.isPlaying;

    private             UnityGuiBackend?  guiBackend;
    private             UnityBatch?       batch;
    private             SmGuiApp?         app;
    private             bool              appAssigned;
    private             int               lastWidth;
    private             int               lastHeight;
    private             Texture?          lastTexture;
    private             bool              receivedMouseInput;
    private             CommandBuffer?    cmdBuf;

    private UnityGuiBackend CreateDefaultBackend()
    {
        var backend = new UnityGuiBackend(SmGuiSettings.DefaultGuiAssets, SmGuiSettings.GetPipeline());
        return backend;
    }

    private void OnDestroy()
    {
        cmdBuf?.Release();
        cmdBuf = null;
        App?.Dispose();
        App = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
    }

    private void Update()
    {
        using var stats = new FrameStatsScope(batch);

        int renderWidth  = Screen.width;
        int renderHeight = Screen.height;

        var backend = Backend;
        if (!backend.pipeline.IsDisposed) {
            batch ??= Backend.CreateBatch();
            backend.NewFrame();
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

    private void UpdateOutputState(int width, int height)
    {
        if (batch == null || batch.TextureHandle == null || width <= 0 || height <= 0) {
            lastWidth = 0;
            lastHeight = 0;
            return;
        }

        var tex = batch.TextureHandle;
        bool sizeChanged = lastWidth != width || lastHeight != height;
        if (sizeChanged || lastTexture != tex || !Application.isPlaying) {
            lastWidth   = width;
            lastHeight  = height;
            lastTexture = tex;
        }
    }
}