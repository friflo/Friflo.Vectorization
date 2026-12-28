// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

#if UNITY_EDITOR
    using UnityEditor;
#endif

using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

// ReSharper disable InconsistentNaming
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


// Asset-backed pipeline resource shared across all SmGuiHost instances.
// [CreateAssetMenu(menuName = "Friflo/SmGui/Gui Pipeline", fileName = "SmGuiPipeline")]
public sealed class SmGuiPipeline : ScriptableObject
{
    [SerializeField] private    Shader?     shader;
    [SerializeField] private    Material?   linearMaterial;
    [SerializeField] private    Material?   nearestMaterial;
    
    [SerializeField] internal   Texture2D?  resizeNS;
    [SerializeField] internal   Texture2D?  resizeWE;
    [SerializeField] internal   Texture2D?  resizeNESW;
    [SerializeField] internal   Texture2D?  resizeNWSE;

    internal readonly           IGuiAssets  assets      = new DefaultGuiAssets();
    internal                    bool        IsDisposed  => _instance == null;

    internal static readonly int MainTexId          = Shader.PropertyToID("_MainTex");
    internal static readonly int ProjectionId       = Shader.PropertyToID("_Projection");
    internal static readonly int VertexBufferId     = Shader.PropertyToID("_SmGuiVertices");
    internal static readonly int BaseVertexId       = Shader.PropertyToID("_BaseVertex");
    internal static readonly int IndexOffsetId      = Shader.PropertyToID("_IndexOffset");
    // shader clipping
    internal static readonly int ScissorRectId      = Shader.PropertyToID("_ScissorRect");
    internal static readonly int UseScissorClipId   = Shader.PropertyToID("_UseScissorClip");

    [NoAutoStaticsCleanup] // prevents  warning UAL0013: A type with static fields,
    private static SmGuiPipeline? _instance;
    
    [NoAutoStaticsCleanup] // prevents  warning UAL0013: A type with static fields,
    private static bool           _hooksRegistered;

    public static SmGuiPipeline Instance
    {
        get
        {
            if (_instance != null) {
                return _instance;
            }
            EnsureLifecycleHooks();
            _instance = FindExistingAsset() ?? CreateRuntimeFallback();
            _instance.EnsureMaterials();
            return _instance;
        }
    }

    internal Material LinearMaterial  => linearMaterial!;
    internal Material NearestMaterial => nearestMaterial!;
    
    private void Awake()
    {
        // Load fallback cursor textures from Assets/Resources if not assigned in the Inspector.
        resizeNS    ??= Resources.Load<Texture2D>("ResizeNS");
        resizeWE    ??= Resources.Load<Texture2D>("ResizeWE");
        resizeNESW  ??= Resources.Load<Texture2D>("ResizeNESW");
        resizeNWSE  ??= Resources.Load<Texture2D>("ResizeNWSE");
    }

    private void Dispose()
    {
        // Release transient materials and clear the cached singleton reference.
        DestroyTransientMaterial(ref linearMaterial);
        DestroyTransientMaterial(ref nearestMaterial);

        //if (assets is IDisposable disposableAssets)
        //    disposableAssets.Dispose();

        if (ReferenceEquals(_instance, this))
            _instance = null;
    }

    private static void DestroyPipeline()
    {
        // Destroy the active pipeline instance on shutdown or domain/play-mode transitions.
        var pipeline = _instance;
        if (pipeline == null)
            return;

        pipeline.Dispose();

        // Keep serialized assets intact; destroy only runtime fallback ScriptableObjects.
        if ((pipeline.hideFlags & HideFlags.HideAndDontSave) != 0)
        {
            if (Application.isPlaying)
                Destroy(pipeline);
            else
                DestroyImmediate(pipeline);
        }
    }

    private static void EnsureLifecycleHooks()
    {
        if (_hooksRegistered)
            return;

        _hooksRegistered = true;
        Application.quitting += OnApplicationQuitting;

#if UNITY_EDITOR
        AssemblyReloadEvents.beforeAssemblyReload   += OnBeforeAssemblyReload;
        EditorApplication.playModeStateChanged      += OnPlayModeStateChanged;
#endif
    }

    private static void OnApplicationQuitting()
    {
        // Clean up in both Player and Editor when exiting.
        DestroyPipeline();
    }

#if UNITY_EDITOR
    private static void OnBeforeAssemblyReload()
    {
        // Tear down before domain reload in the Editor.
        DestroyPipeline();
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.ExitingPlayMode) {
            DestroyPipeline();
        }
    }
#endif

    private void OnEnable()
    {
        // Keep the asset reference aligned when Unity loads it from disk.
        EnsureLifecycleHooks();
        if (_instance == null) {
            _instance = this;
        }
        EnsureMaterials();
    }

    private void EnsureMaterials()
    {
        var resolvedShader = shader != null
            ? shader
            : Shader.Find("Hidden/Friflo/SmGui")
              ?? throw new InvalidOperationException("Shader 'Hidden/Friflo/SmGui' not found.");

        shader = resolvedShader;

        if (linearMaterial == null)
            linearMaterial = CreateMaterial(resolvedShader, "SmGuiLinearMat");

        if (nearestMaterial == null)
            nearestMaterial = CreateMaterial(resolvedShader, "SmGuiNearestMat");
    }

    private static Material CreateMaterial(Shader targetShader, string name)
    {
        return new Material(targetShader) {
            name      = name,
            hideFlags = HideFlags.DontSave
        };
    }

    private static void DestroyTransientMaterial(ref Material? material)
    {
        if (material == null)
            return;

        // Keep serialized asset materials intact; only destroy runtime/edit-created instances.
        if ((material.hideFlags & HideFlags.DontSave) != 0)
        {
            if (Application.isPlaying)
                Destroy(material);
            else
                DestroyImmediate(material);
        }

        material = null;
    }

    private static SmGuiPipeline? FindExistingAsset()
    {
#if UNITY_EDITOR
        var guids = AssetDatabase.FindAssets($"t:{nameof(SmGuiPipeline)}");
        for (var i = 0; i < guids.Length; i++)
        {
            var path = AssetDatabase.GUIDToAssetPath(guids[i]);
            var asset = AssetDatabase.LoadAssetAtPath<SmGuiPipeline>(path);
            if (asset != null)
                return asset;
        }
#endif
        return Resources.Load<SmGuiPipeline>("SmGuiPipeline");
    }

    private static SmGuiPipeline CreateRuntimeFallback()
    {
        var asset = CreateInstance<SmGuiPipeline>();
        asset.name      = "SmGuiPipeline (Runtime)";
        asset.hideFlags = HideFlags.HideAndDontSave;
        return asset;
    }
}