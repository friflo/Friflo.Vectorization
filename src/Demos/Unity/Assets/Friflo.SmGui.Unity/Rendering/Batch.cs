// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Generic   = System.Collections.Generic;

// ReSharper disable UseNullPropagation
// ReSharper disable ConvertToAutoPropertyWithPrivateSetter
// ReSharper disable RedundantArgumentDefaultValue
// ReSharper disable ReplaceSliceWithRangeIndexer
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


public sealed class UnityBatch : SmBatch
{
    public              RenderTexture?  OutputTexture   => outputTexture;

    private readonly    Material        material;
    private readonly    Material        nearestMaterial;

    private readonly    Generic.Dictionary<(Texture Texture, FilterMode Filter, Material Material), MaterialPropertyBlock> propertyBlockCache = new();

    private             RenderTexture?  outputTexture;
    private             int             targetWidth;
    private             int             targetHeight;

    internal UnityBatch(UnityGuiBackend backend, int maxVertices)
        : base(default, backend, maxVertices, null)
    {
        var pipeline    = backend.pipeline;
        material        = SmGuiPipeline.Instance.LinearMaterial;
        nearestMaterial = SmGuiPipeline.Instance.NearestMaterial;
    }

    protected override void InitBatch() { }

    private static readonly System.Numerics.Matrix4x4 FlipYMatrix = System.Numerics.Matrix4x4.Identity; // System.Numerics.Matrix4x4.Scale(new Vector3(1f, -1f, 1f));  todo

    public void DrawCommandList(CommandBuffer cmdBuf, int viewportWidth, int viewportHeight, in Color clearColor)
    {
        EndBatch();

        if (DrawList.Length == 0 || viewportWidth <= 0 || viewportHeight <= 0) {
            return;
        }

        if (!EnsureOffscreenTarget(viewportWidth, viewportHeight)) {
            return;
        }

        cmdBuf.SetRenderTarget(outputTexture);
        cmdBuf.ClearRenderTarget(RTClearFlags.Color, clearColor, 1f, 0);

        var vertexBuffer = (UnityOffscreenBuffer<Vertex2D>)gpuVertexBuffer;
        var indexBuffer  = (UnityOffscreenBuffer<uint>)gpuIndexBuffer;

        // Bind the vertex buffer once before issuing procedural draw calls.
        cmdBuf.SetGlobalBuffer(SmGuiPipeline.VertexBufferId, vertexBuffer.buffer);

        var scissor = new Rect(0, 0, viewportWidth, viewportHeight);
        cmdBuf.EnableScissorRect(scissor);

        for (int i = 0; i < DrawList.Length; i++) {
            ref readonly var drawCmd = ref DrawList[i];
            if (drawCmd.indexView.length <= 0) {
                continue;
            }
            var targetScissor = new Rect(
                drawCmd.scissor.pos.X,
                drawCmd.scissor.pos.Y,
                drawCmd.scissor.size.X,
                drawCmd.scissor.size.Y);
            if (targetScissor != scissor) {
                scissor = targetScissor;
                cmdBuf.EnableScissorRect(scissor);
            }

            var block = GetOrCreateCommandPropertyBlock(drawCmd, out var activeMaterial);
            if (block == null) {
                continue;
            }

            // Flip Y axis in projection matrix when backend requires it.
            var flipped = SystemInfo.graphicsUVStartsAtTop
                ? drawCmd.projection * FlipYMatrix
                : drawCmd.projection;
            
            var unityMatrix = MemoryMarshal.Cast<System.Numerics.Matrix4x4, Matrix4x4>(MemoryMarshal.CreateReadOnlySpan(ref flipped, 1))[0];
            // TODO   Transpose only if the shader expects the opposite matrix layout.
            
            block.SetMatrix(SmGuiPipeline.ProjectionId, unityMatrix);

            var baseVertex  = drawCmd.vertexView.offset;
            var indexOffset = drawCmd.indexView.offset;
            block.SetInt(SmGuiPipeline.BaseVertexId, baseVertex);
            block.SetInt(SmGuiPipeline.IndexOffsetId, indexOffset);

            cmdBuf.DrawProcedural(
                indexBuffer.buffer,
                Matrix4x4.identity,
                activeMaterial,
                0,
                MeshTopology.Triangles,
                drawCmd.indexView.length,
                1,
                block);
        }

        cmdBuf.DisableScissorRect();
    }

    private MaterialPropertyBlock? GetOrCreateCommandPropertyBlock(in DrawCommand cmd, out Material activeMaterial)
    {
        var offscreenTex = (UnityOffscreenTexture)cmd.texture.native;
        activeMaterial = cmd.samplerFilter == SamplerFilter.Nearest ? nearestMaterial : material;
        if (offscreenTex.IsDisposed || offscreenTex.Texture == null) {
            return null;
        }

        var tex    = offscreenTex.Texture;
        var filter = cmd.samplerFilter == SamplerFilter.Nearest ? FilterMode.Point : FilterMode.Bilinear;
        var key    = (tex, filter, activeMaterial);

        if (propertyBlockCache.TryGetValue(key, out var cached)) {
            return cached;
        }

        var created = new MaterialPropertyBlock();
        created.SetTexture(SmGuiPipeline.MainTexId, tex);
        propertyBlockCache[key] = created;
        return created;
    }

    private bool EnsureOffscreenTarget(int width, int height)
    {
        if (outputTexture != null && targetWidth == width && targetHeight == height) {
            return true;
        }

        FreeOffscreenTarget();
        targetWidth  = width;
        targetHeight = height;
        
        var desc = new RenderTextureDescriptor(width, height) {
            graphicsFormat = GraphicsFormat.R8G8B8A8_SRGB,
            depthBufferBits = 0,
            msaaSamples = 1,
            mipCount = 0,
            useMipMap = false,
            autoGenerateMips = false,
            sRGB = false
        };

        var rt = new RenderTexture(desc) { name = "SmGuiOutputTexture", hideFlags = HideFlags.HideAndDontSave };
        rt.Create();
        outputTexture = rt;
        return outputTexture != null;
    }

    private void FreeOffscreenTarget()
    {
        outputTexture?.Release();
        outputTexture = null;
        targetWidth = 0;
        targetHeight = 0;
    }

    public override void Dispose()
    {
        propertyBlockCache.Clear();

        FreeOffscreenTarget();

        base.Dispose();
    }
}
