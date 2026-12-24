// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

#nullable enable

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity.Editor;

[CustomEditor(typeof(SmGuiHost))]
public sealed class SmGuiHostEditor : UnityEditor.Editor
{
    private SerializedProperty? clearColorProp;
    private SerializedProperty? canvasSizeProp;
    private SerializedProperty? offscreenProp;
    private SerializedProperty? outputImageProp;
    private SerializedProperty? inputModeProp;
    private SerializedProperty? newScriptProp;

    private void OnEnable()
    {
        clearColorProp  = serializedObject.FindProperty("ClearColor");
        canvasSizeProp  = serializedObject.FindProperty("canvasSize");
        offscreenProp   = serializedObject.FindProperty("offscreen");
        outputImageProp = serializedObject.FindProperty("outputImage");
        inputModeProp   = serializedObject.FindProperty("inputMode");
        newScriptProp   = serializedObject.FindProperty("newScriptName");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        var host    = (SmGuiHost)target;

        if (clearColorProp != null) {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(clearColorProp.displayName);
            GUILayout.FlexibleSpace();
            EditorGUILayout.PropertyField(clearColorProp, GUIContent.none, GUILayout.Width(50));
            EditorGUILayout.EndHorizontal();
        }

        CanvasSizeField(host);
        
        if (offscreenProp != null) { EditorGUILayout.PropertyField(offscreenProp); }

        if (outputImageProp != null) { EditorGUILayout.PropertyField(outputImageProp); }
        
        InputModeField();

        // Draw remaining serialized fields while skipping the script reference.
        DrawPropertiesExcluding(serializedObject, "m_Script", "ClearColor", "canvasSize", "offscreen", "outputImage", "inputMode", "newScriptName");

        // Persist modified SerializedProperty values back to the target object.
        serializedObject.ApplyModifiedProperties();

        AddScriptsUI(host);
    }
    
    private void InputModeField()
    {
        if (inputModeProp == null) {
            return;
        }
        EditorGUILayout.PropertyField(inputModeProp);
        if ((SmGuiHost.InputMode)inputModeProp.enumValueIndex == SmGuiHost.InputMode.EventSystem) {
            var hasEventSystem = FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null;
            if (!hasEventSystem) {
                EditorGUILayout.HelpBox("Requires an active EventSystem with an InputSystemUIInputModule in the scene.", MessageType.Info);
            }
        }
    }
    
    private void CanvasSizeField(SmGuiHost host)
    {
        var canvas = host.GetCanvas();
        bool isWorldSpace = canvas != null && canvas.renderMode == RenderMode.WorldSpace;

        // Disable canvasSize outside WorldSpace so users see it has no effect there.
        EditorGUI.BeginDisabledGroup(!isWorldSpace);
        if (canvasSizeProp != null) {
            bool hasMismatch = isWorldSpace && host.transform is RectTransform rt && HasAspectMismatch(rt, canvasSizeProp.vector2IntValue);

            if (hasMismatch && host.transform is RectTransform mismatchRect)
            {
                EditorGUILayout.HelpBox("Canvas Size aspect ratio does not match Rect Transform Width/Height.", MessageType.Warning);

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PrefixLabel(new GUIContent(" "));
                if (GUILayout.Button("Adjust Size", EditorStyles.miniButton))
                {
                    // Sync width to match the current RectTransform aspect ratio while keeping height.
                    var size = canvasSizeProp.vector2IntValue;
                    float rtAspect = mismatchRect.rect.height > 0f ? mismatchRect.rect.width / mismatchRect.rect.height : 16f / 9f;
                    size.x = Mathf.Max(1, Mathf.RoundToInt(size.y * rtAspect));

                    serializedObject.Update();
                    canvasSizeProp.vector2IntValue = size;
                    serializedObject.ApplyModifiedProperties();
                    host.canvasSize = size;
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.PropertyField(canvasSizeProp);
        }
        EditorGUI.EndDisabledGroup();
    }

    private static bool HasAspectMismatch(RectTransform rt, Vector2Int canvasSize)
    {
        // Avoid false positives when the RectTransform or canvas size is degenerate.
        if (rt.rect.height <= 0f || canvasSize.y <= 0)
            return false;

        float rtAspect = rt.rect.width / rt.rect.height;
        float canvasAspect = (float)canvasSize.x / canvasSize.y;
        return Mathf.Abs(rtAspect - canvasAspect) > 0.01f;
    }
    
    private void AddScriptsUI(SmGuiHost host)
    {
        var go          = host.gameObject;
        var scriptName  = newScriptProp?.stringValue ?? "MyGui";

        foreach (var comp in go.GetComponents<Component>()) {
            if (comp == null) { continue; }
            if (comp is SmGuiHost) { continue; }
            if (comp.GetType().Name == scriptName) {
                return;
            }
        }
        
        EditorGUILayout.Space();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PrefixLabel("New Script");
        if (newScriptProp != null) {
            newScriptProp.stringValue = EditorGUILayout.TextField(newScriptProp.stringValue);
        }
        if (GUILayout.Button("Create")) {
            CreateGuiScripts.Create(scriptName);
            CreateGuiScripts.Queue(host.gameObject, scriptName);
        }
        EditorGUILayout.EndHorizontal();
        serializedObject.ApplyModifiedProperties();
    }
}

#endif
