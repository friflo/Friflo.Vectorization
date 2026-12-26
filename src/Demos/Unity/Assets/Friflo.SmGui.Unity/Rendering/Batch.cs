// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Generic   = System.Collections.Generic;

// ReSharper disable MergeIntoPattern
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable RedundantArgumentDefaultValue
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;

public readonly struct DrawContext
{
    public readonly Vector2Int  viewport;
    public readonly Matrix4x4   hostToClipMatrix;
    public readonly Color       clearColor;
    public readonly bool        worldSpace;
    public readonly Rect        hostRect;
    public readonly bool        flipY;
    public readonly bool        offscreen;
    
    public DrawContext(Vector2Int viewport) {
        this.viewport   = viewport;
        offscreen       = true;
    }
    
    public DrawContext(Vector2Int viewport, Color clearColor, in Matrix4x4 hostToClipMatrix, bool worldSpace, Rect hostRect, bool flipY) {
        this.viewport           = viewport;
        this.clearColor         = clearColor;
        this.hostToClipMatrix   = hostToClipMatrix;
        this.worldSpace         = worldSpace;
        this.hostRect           = hostRect;
        this.flipY              = flipY;
        offscreen               = false;
    }
}

public sealed class UnityBatch : SmBatch
{
    private readonly    Material        material;
    private readonly    Material        nearestMaterial;

    private readonly    Generic.Dictionary<(Texture Texture, FilterMode Filter, Material Material), MaterialPropertyBlock> propertyBlockCache = new();


    internal UnityBatch(UnityGuiBackend backend, int maxVertices)
        : base(default, backend, maxVertices, null)
    {
        material        = SmGuiPipeline.Instance.LinearMaterial;
        nearestMaterial = SmGuiPipeline.Instance.NearestMaterial;
    }

    protected override void InitBatch() { }

    private static readonly System.Numerics.Matrix4x4 FlipYMatrix = System.Numerics.Matrix4x4.CreateScale(1f, -1f, 1f);

    public void DrawCommandList(CommandBuffer cmdBuf, in DrawContext cx)
    {
        EndBatch();
        var viewportWidth   = cx.viewport.x;
        var viewportHeight  = cx.viewport.y;
        
        if (!cx.offscreen) { 
            // TODO
        }

        if (DrawList.Length == 0 || viewportWidth <= 0 || viewportHeight <= 0) {
            return;
        }

        var vertexBuffer = (UnityBuffer<Vertex2D>)gpuVertexBuffer;
        var indexBuffer  = (UnityBuffer<uint>)gpuIndexBuffer;

        // Bind the vertex buffer once before issuing procedural draw calls.
        cmdBuf.SetGlobalBuffer(SmGuiPipeline.VertexBufferId, vertexBuffer.buffer);

        var isWorldSpaceHost = !cx.offscreen && cx.worldSpace;
        var currentScissor = new Rect(0, 0, viewportWidth, viewportHeight);
        if (!isWorldSpaceHost) {
            cmdBuf.EnableScissorRect(currentScissor);
        }

        for (int i = 0; i < DrawList.Length; i++)
        {
            ref readonly var drawCmd = ref DrawList[i];
            if (drawCmd.indexView.length <= 0) {
                continue;
            }
            var scissor = drawCmd.scissor;
            var posY    = cx.flipY ? viewportHeight - scissor.pos.Y - scissor.size.Y : scissor.pos.Y;
            var targetScissor = new Rect(scissor.pos.X,  posY,
                                         scissor.size.X, scissor.size.Y);
            if (!isWorldSpaceHost && targetScissor != currentScissor) {
                currentScissor = targetScissor;
                cmdBuf.EnableScissorRect(currentScissor);
            }

            var block = GetOrCreateCommandPropertyBlock(drawCmd, out var activeMaterial);
            if (block == null) {
                continue;
            }

            var flipped = cx.flipY ? drawCmd.projection * FlipYMatrix
                : drawCmd.projection;
            
            var unityMatrix = MemoryMarshal.Cast<System.Numerics.Matrix4x4, Matrix4x4>(MemoryMarshal.CreateReadOnlySpan(ref flipped, 1))[0];
            
            // Map normalized GUI coordinates into hostRect before applying world/camera transform.
            if (isWorldSpaceHost) {
                // Map GUI coordinates [0...width, 0...height] to Ndc (Normalized Device Coordinates) [-1...1]
                var guiToNdc = Matrix4x4.identity;
                guiToNdc.m00 =  2f / viewportWidth;
                guiToNdc.m03 = -1f;
                guiToNdc.m11 = -2f / viewportHeight;
                guiToNdc.m13 =  1f;

                var rectOffset = Matrix4x4.Translate(new Vector3(cx.hostRect.center.x, cx.hostRect.center.y, 0f));
                var rectScale = Matrix4x4.Scale(new Vector3(cx.hostRect.width * 0.5f, cx.hostRect.height * 0.5f, 1f));
                unityMatrix = cx.hostToClipMatrix * rectOffset * rectScale * guiToNdc;
            }
            block.SetMatrix(SmGuiPipeline.ProjectionId, unityMatrix);

            // Pass GUI-space scissor bounds and toggle shader clipping for WorldSpace hosts.
            var scissorRect = isWorldSpaceHost
                ? new Vector4(scissor.pos.X, scissor.pos.Y, scissor.pos.X + scissor.size.X, scissor.pos.Y + scissor.size.Y)
                : new Vector4(0f, 0f, viewportWidth, viewportHeight);
            block.SetVector(SmGuiPipeline.ScissorRectId, scissorRect);
            block.SetFloat(SmGuiPipeline.UseScissorClipId, isWorldSpaceHost ? 1f : 0f);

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

        if (!isWorldSpaceHost) {
            cmdBuf.DisableScissorRect();
        }
    }

    private MaterialPropertyBlock? GetOrCreateCommandPropertyBlock(in DrawCommand cmd, out Material activeMaterial)
    {
        var texture = (UnityTexture)cmd.texture.native;
        activeMaterial = cmd.samplerFilter == SamplerFilter.Nearest ? nearestMaterial : material;
        if (texture.IsDisposed || texture.Texture == null) {
            return null;
        }

        var tex    = texture.Texture;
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

    public override void Dispose()
    {
        propertyBlockCache.Clear();

        base.Dispose();
    }
}
