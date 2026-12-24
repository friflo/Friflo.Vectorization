// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


#nullable enable

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


internal sealed class SmGuiRenderFeature : ScriptableRendererFeature
{
    [SerializeField]
    private RenderPassEvent passEvent = RenderPassEvent.AfterRenderingPostProcessing;

    private SmGuiRenderPass renderPass;
    private SmGuiHost?      host;


    internal void SetHost(SmGuiHost? host)
    {
        this.host = host;
        renderPass?.SetHost(host);
    }




    public override void Create()
    {
        renderPass = new SmGuiRenderPass(host) {
            renderPassEvent = passEvent
        };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (renderingData.cameraData.cameraType != CameraType.Game || renderPass == null || host == null) {
            return;
        }

        renderPass.SetHost(host);
        renderPass.renderPassEvent = passEvent;

        renderer.EnqueuePass(renderPass);
    }
}


internal sealed class SmGuiRenderPass : ScriptableRenderPass
{
    private SmGuiHost? host;

    private sealed class PassData
    {
        public SmGuiHost        host;
        public TextureHandle    activeColor;
        public int              width;
        public int              height;
    }

    internal SmGuiRenderPass(SmGuiHost? host) {
        this.host = host;
    }

    internal void SetHost(SmGuiHost? host) {
        this.host = host;
    }

    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        if (host == null) { //  || !host.HasCommandsToDraw) {   todo  HasCommandsToDraw required?
            return;
        }

        var resourceData = frameData.Get<UniversalResourceData>();
        var cameraData   = frameData.Get<UniversalCameraData>();

        using var builder = renderGraph.AddUnsafePass<PassData>("SmGui Direct Pass", out var passData);
        passData.host        = host;
        passData.activeColor = resourceData.activeColorTexture;
        passData.width       = cameraData.cameraTargetDescriptor.width;
        passData.height      = cameraData.cameraTargetDescriptor.height;

        builder.UseTexture(resourceData.activeColorTexture, AccessFlags.ReadWrite);
        builder.SetRenderFunc(static (PassData data, UnsafeGraphContext ctx) => {
            // Bridge UnsafeCommandBuffer to CommandBuffer for DrawCommandList.
            var cmd = CommandBufferHelpers.GetNativeCommandBuffer(ctx.cmd);
            var target = new RenderTargetIdentifier(data.activeColor);
            data.host.DrawDirect(cmd, target, data.width, data.height);
        });
    }
}

