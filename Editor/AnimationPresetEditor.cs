using System.IO;
using UnityEditor;
using UnityEngine;

namespace OzhogiTools.Editor
{
    [CustomEditor(typeof(AnimationPreset))]
    public class AnimationPresetEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            SerializedProperty rootBones = serializedObject.FindProperty("rootBones");
            SerializedProperty exportPath = serializedObject.FindProperty("exportPath");

            EditorGUILayout.PropertyField(rootBones, true);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(exportPath);
            if (GUILayout.Button("...", GUILayout.Width(30), GUILayout.Height(18)))
            {
                OpenFolderDialog(exportPath);
            }
            EditorGUILayout.EndHorizontal();

            serializedObject.ApplyModifiedProperties();
        }

        private void OpenFolderDialog(SerializedProperty exportPathProperty)
        {
            string currentPath = exportPathProperty.stringValue;
            string absoluteDefault = "Assets";

            if (!string.IsNullOrEmpty(currentPath))
            {
                string fullPath = Path.GetFullPath(currentPath).Replace("\\", "/");
                if (Directory.Exists(fullPath))
                {
                    absoluteDefault = fullPath;
                }
            }

            string selectedPath = EditorUtility.OpenFolderPanel("Select export folder", absoluteDefault, "");
            if (string.IsNullOrEmpty(selectedPath))
            {
                return;
            }

            string relativePath = GetRelativePath(selectedPath);
            if (relativePath == null)
            {
                EditorUtility.DisplayDialog("Invalid Folder", "Please select a folder inside the Assets directory.", "OK");
                return;
            }

            exportPathProperty.stringValue = relativePath;
        }

        private static string GetRelativePath(string absolutePath)
        {
            string dataPath = Application.dataPath.Replace("\\", "/");
            absolutePath = absolutePath.Replace("\\", "/");

            if (absolutePath.StartsWith(dataPath))
            {
                return "Assets" + absolutePath.Substring(dataPath.Length);
            }

            return null;
        }
    }
}