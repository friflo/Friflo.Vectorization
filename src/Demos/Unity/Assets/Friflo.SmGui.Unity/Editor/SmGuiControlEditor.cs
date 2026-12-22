// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

#nullable enable

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity.Editor
{
    [CustomEditor(typeof(SmGuiControl))]
    public sealed class SmGuiControlEditor : UnityEditor.Editor
    {
        private SerializedProperty? clearColorProp;
        private SerializedProperty? canvasSizeProp;
        private SerializedProperty? outputImageProp;

        private void OnEnable()
        {
            clearColorProp  = serializedObject.FindProperty("ClearColor");
            canvasSizeProp  = serializedObject.FindProperty("canvasSize");
            outputImageProp = serializedObject.FindProperty("outputImage");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var control      = (SmGuiControl)target;
            var canvas       = control.GetCanvas();
            bool isWorldSpace = canvas != null && canvas.renderMode == RenderMode.WorldSpace;

            if (clearColorProp != null) { EditorGUILayout.PropertyField(clearColorProp); }

            // Disable canvasSize outside WorldSpace so users see it has no effect there.
            EditorGUI.BeginDisabledGroup(!isWorldSpace);
            if (canvasSizeProp != null) { EditorGUILayout.PropertyField(canvasSizeProp); }
            EditorGUI.EndDisabledGroup();

            if (outputImageProp != null) { EditorGUILayout.PropertyField(outputImageProp); }

            // Draw remaining serialized fields while skipping the script reference.
            DrawPropertiesExcluding(serializedObject, "m_Script", "ClearColor", "canvasSize", "outputImage");

            EditorGUILayout.Space();
            if (GUILayout.Button("Add GUI Script")) {
                var script = "MyGuiTest";
                CreateGuiScripts.Create(script);
                CreateGuiScripts.Queue(control.gameObject, script);
            }
            serializedObject.ApplyModifiedProperties();
        }
    }
}

#endif
