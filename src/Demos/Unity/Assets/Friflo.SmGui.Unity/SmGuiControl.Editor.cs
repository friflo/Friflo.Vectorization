// ReSharper disable RedundantUsingDirective
// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using System.Diagnostics;
using UnityEngine;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


public sealed partial class SmGuiControl
{
#if UNITY_EDITOR
    [SerializeField, HideInInspector] private   Vector2     worldSizeDelta;
    [SerializeField, HideInInspector] private   Vector3     worldPos;
    [SerializeField, HideInInspector] private   Quaternion  worldRot = Quaternion.identity;
    [SerializeField, HideInInspector] private   Vector3     worldScale = Vector3.one;
    [SerializeField, HideInInspector] private   bool        hasWorldPose;
    [SerializeField, HideInInspector] private   RenderMode  prevRenderMode;
    //
    [SerializeField, HideInInspector] internal  string      newScriptName = "MyGui";
    
    private void SyncWorldPose()
    {
        if (Application.isPlaying) { return; }
        var canvas = GetCanvas();
        if (canvas == null) { return; }
        var mode = canvas.renderMode;
        if (mode == RenderMode.WorldSpace) {
            if (prevRenderMode != RenderMode.WorldSpace && hasWorldPose) {
                var rt = rectTransform ??= GetComponent<RectTransform>();
                UnityEditor.Undo.RecordObject(rt, "Restore World Pose");
                rt.sizeDelta = worldSizeDelta;
                rt.anchoredPosition3D = worldPos;
                rt.localRotation = worldRot;
                rt.localScale = worldScale;
            }
            CaptureWorldPose();
        }
        prevRenderMode = mode;
    }

    private void CaptureWorldPose()
    {
        var canvas = GetCanvas();
        var rt = rectTransform ??= GetComponent<RectTransform>();
        if (canvas == null || canvas.renderMode != RenderMode.WorldSpace || rt.sizeDelta.x <= 0f || rt.sizeDelta.y <= 0f) { return; }
        worldSizeDelta = rt.sizeDelta;
        worldPos = rt.anchoredPosition3D;
        worldRot = rt.localRotation;
        worldScale = rt.localScale;
        hasWorldPose = true;
    }
    
#else
    [Conditional("UNITY_EDITOR")]   private void SyncWorldPose() {}
    [Conditional("UNITY_EDITOR")]   private void CaptureWorldPose() {}
#endif
}