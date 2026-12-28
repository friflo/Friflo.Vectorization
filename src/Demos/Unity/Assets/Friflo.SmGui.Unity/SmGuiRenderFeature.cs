// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


#nullable enable

using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// ReSharper disable ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


internal sealed class SmGuiRenderFeature : ScriptableRendererFeature
{
    [SerializeField]
    private RenderPassEvent passEvent = RenderPassEvent.AfterRenderingPostProcessing;

    private                 SmGuiRenderPass?    renderPass;
    
    [NoAutoStaticsCleanup] // prevents  warning UAL0013: A type with static fields,
    private static readonly List<SmGuiHost>     Hosts = [];


    internal static void AddHost(SmGuiHost host)
    {
        if (Hosts.Contains(host)) {
            return;
        }
        Hosts.Add(host);
    }

    internal static void RemoveHost(SmGuiHost host)
    {
        Hosts.Remove(host);
    }


    public override void Create()
    {
        renderPass = new SmGuiRenderPass(Hosts) {
            renderPassEvent = passEvent
        };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        var cameraType = renderingData.cameraData.cameraType;
        if (cameraType != CameraType.Game && cameraType != CameraType.SceneView) {
            return;
        }
        renderPass?.renderPassEvent = passEvent;
        renderPass?.cameraType      = cameraType;
        renderer.EnqueuePass(renderPass);
    }
}


internal sealed class SmGuiRenderPass : ScriptableRenderPass
{
    private readonly    List<SmGuiHost> hosts;
    internal            CameraType      cameraType;

    private sealed class PassData
    {
        internal readonly   List<SmGuiHost> activeHosts = [];
        internal            TextureHandle   activeColor;
        internal            TextureHandle   activeDepth;
        internal            int             width;
        internal            int             height;
        internal            CameraType      cameraType;
    }

    internal SmGuiRenderPass(List<SmGuiHost> hosts) {
        this.hosts = hosts;
    }

    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        var count = 0;
        for (var i = 0; i < hosts.Count; i++) {
            var host = hosts[i];
            if (host != null && host.HasCommandsToDraw) {
                count++;
            }
        }
        if (count == 0) {
            return;
        }

        var resourceData = frameData.Get<UniversalResourceData>();
        var cameraData   = frameData.Get<UniversalCameraData>();

        using var builder = renderGraph.AddUnsafePass<PassData>("SmGui Direct Pass", out var passData);
        var activeHosts = passData.activeHosts;
        activeHosts.Clear();
        foreach (var host in  hosts) {
            if (host != null && host.HasCommandsToDraw) {
                activeHosts.Add(host);
            }
        }

        passData.activeColor = resourceData.activeColorTexture;
        passData.activeDepth = resourceData.activeDepthTexture;
        passData.width       = cameraData.cameraTargetDescriptor.width;
        passData.height      = cameraData.cameraTargetDescriptor.height;
        passData.cameraType  = cameraType;

        builder.UseTexture(resourceData.activeColorTexture, AccessFlags.ReadWrite);
        builder.SetRenderFunc<PassData>(RenderHosts);
    }
    
    private static void RenderHosts(PassData data, UnsafeGraphContext ctx)
    {
        // Bridge UnsafeCommandBuffer to CommandBuffer for DrawCommandList.
        var cmd = CommandBufferHelpers.GetNativeCommandBuffer(ctx.cmd);
        var target = new RenderTargetIdentifier(data.activeColor);

        foreach (var host in data.activeHosts)
        {
            var canvas = host.GetCanvas();
            if (canvas == null) continue;
            Vector2Int  size;
            Matrix4x4   hostToClipMatrix    = default;
            Rect        hostRect            = default;
            bool        isDirectWorldSpace  = false;
            bool        flipY               = false;
            switch (canvas.renderMode)
            {
                case RenderMode.ScreenSpaceOverlay:
                case RenderMode.ScreenSpaceCamera:
                    size    = new Vector2Int(data.width, data.height);
                    flipY   = true;
                    cmd.SetRenderTarget(target);
                    break;
                case RenderMode.WorldSpace:
                    var depth = new RenderTargetIdentifier(data.activeDepth);
                    cmd.SetRenderTarget(target, depth);
                    size            = new Vector2Int(host.canvasSize.x, host.canvasSize.y);
                    hostRect        = host.rectTransform!.rect;
                    var viewProj    = GetViewProjectionMatrix(canvas, data.cameraType);
                    hostToClipMatrix = viewProj * host.rectTransform!.localToWorldMatrix;
                    isDirectWorldSpace = true;
                    break;
                default:
                    continue;
            }
            var drawContext = new DrawContext(size, hostToClipMatrix, isDirectWorldSpace, hostRect, flipY);
            host.Render(cmd, drawContext);
        }
    }
    
    private static Matrix4x4 GetViewProjectionMatrix(Canvas canvas, CameraType cameraType)
    {
        Camera? worldCamera = null;
#if UNITY_EDITOR
        if (cameraType == CameraType.SceneView) {
            var sceneView = UnityEditor.SceneView.currentDrawingSceneView ?? UnityEditor.SceneView.lastActiveSceneView;
            worldCamera = sceneView != null ? sceneView.camera : null;
        }
#endif
        if (worldCamera == null) {
            worldCamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        }
        return worldCamera != null
            ? GL.GetGPUProjectionMatrix(worldCamera.projectionMatrix, true) * worldCamera.worldToCameraMatrix
            : Matrix4x4.identity;
    }
}

