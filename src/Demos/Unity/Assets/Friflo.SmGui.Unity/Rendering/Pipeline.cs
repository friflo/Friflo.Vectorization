// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using System;
using UnityEngine;

// ReSharper disable RedundantArgumentDefaultValue
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Unity;


public sealed class UnityGuiPipeline
{
    public              bool        IsDisposed => isDisposed;
    private             bool        isDisposed;

    internal readonly   Material    linearMaterial;
    internal readonly   Material    nearestMaterial;

    internal static readonly int MainTexId      = Shader.PropertyToID("_MainTex");
    internal static readonly int ProjectionId   = Shader.PropertyToID("_Projection");
    internal static readonly int VertexBufferId = Shader.PropertyToID("_SmGuiVertices");
    internal static readonly int BaseVertexId   = Shader.PropertyToID("_BaseVertex");
    internal static readonly int IndexOffsetId  = Shader.PropertyToID("_IndexOffset");

    internal UnityGuiPipeline()
    {
        var shader = Shader.Find("Hidden/Friflo/SmGui")
                     ?? throw new InvalidOperationException("Shader 'Hidden/Friflo/SmGui' not found.");
        linearMaterial  = new Material(shader) { name = "SmGuiLinearMat" };
        nearestMaterial = new Material(shader) { name = "SmGuiNearestMat" };
    }

    internal void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        if (nearestMaterial != null) {
            UnityEngine.Object.DestroyImmediate(nearestMaterial);
        }
        if (linearMaterial != null) {
            UnityEngine.Object.DestroyImmediate(linearMaterial);
        }
    }
}