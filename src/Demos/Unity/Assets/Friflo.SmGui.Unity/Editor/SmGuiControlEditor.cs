// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

#nullable enable

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity.Editor;

[CustomEditor(typeof(SmGuiControl))]
public sealed class SmGuiControlEditor : UnityEditor.Editor
{
    private SerializedProperty? clearColorProp;
    private SerializedProperty? canvasSizeProp;
    private SerializedProperty? outputImageProp;
    private SerializedProperty? newScriptProp;

    private void OnEnable()
    {
        clearColorProp  = serializedObject.FindProperty("ClearColor");
        canvasSizeProp  = serializedObject.FindProperty("canvasSize");
        outputImageProp = serializedObject.FindProperty("outputImage");
        newScriptProp   = serializedObject.FindProperty("newScriptName");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        var control      = (SmGuiControl)target;
        var canvas       = control.GetCanvas();
        bool isWorldSpace = canvas != null && canvas.renderMode == RenderMode.WorldSpace;

        if (clearColorProp != null) {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(clearColorProp.displayName);
            GUILayout.FlexibleSpace();
            EditorGUILayout.PropertyField(clearColorProp, GUIContent.none, GUILayout.Width(50));
            EditorGUILayout.EndHorizontal();
        }

        // Disable canvasSize outside WorldSpace so users see it has no effect there.
        EditorGUI.BeginDisabledGroup(!isWorldSpace);
        if (canvasSizeProp != null) { EditorGUILayout.PropertyField(canvasSizeProp); }
        EditorGUI.EndDisabledGroup();

        if (outputImageProp != null) { EditorGUILayout.PropertyField(outputImageProp); }

        // Draw remaining serialized fields while skipping the script reference.
        DrawPropertiesExcluding(serializedObject, "m_Script", "ClearColor", "canvasSize", "outputImage", "newScriptName");

        // Persist modified SerializedProperty values back to the target object.
        serializedObject.ApplyModifiedProperties();

        AddScriptsUI(control);
    }
    
    private void AddScriptsUI(SmGuiControl control)
    {
        var go          = control.gameObject;
        var scriptName  = newScriptProp?.stringValue ?? "MyGui";

        foreach (var comp in go.GetComponents<Component>()) {
            if (comp == null) { continue; }
            if (comp is SmGuiControl) { continue; }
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
            CreateGuiScripts.Queue(control.gameObject, scriptName);
        }
        EditorGUILayout.EndHorizontal();
        serializedObject.ApplyModifiedProperties();
    }
}

#endif
