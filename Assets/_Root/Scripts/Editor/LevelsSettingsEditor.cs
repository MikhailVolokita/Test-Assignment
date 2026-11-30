using UnityEditor;
using UnityEngine;

namespace MergeBlast.Editor
{
    [CustomEditor(typeof(LevelsSettings))]
    public sealed class LevelsSettingsEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var settings = (LevelsSettings)target;
            EditorGUILayout.HelpBox("Gameplay Levels define spawner Tier, Count, Time, Spacing, Health and optional Spawn Tier. Enable Spawn Next When Field Cleared to advance the next arrival after every ball is destroyed; its cooldown then restarts. Ball Icon is used by Character's child Images. Level Icon and Name override the cycling visual theme when assigned. Visual Themes cycle independently of Gameplay Levels.", MessageType.Info);
            if (settings.Levels == null || settings.Levels.Count == 0)
            {
                EditorGUILayout.HelpBox("Add levels and assign their Background and Ground sprites.", MessageType.Info);
                return;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Quick background preview", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Preview switches Background and Ground together, before Play Mode or during gameplay. Set positions and sizes once in the scene; preview never changes them. Disable the override to return to the actual level.", MessageType.Info);

            var names = new string[settings.Levels.Count];
            for (int i = 0; i < names.Length; i++)
            {
                var entry = settings.Levels[i];
                string name = entry != null && !string.IsNullOrWhiteSpace(entry.Name) ? entry.Name : "Level " + (i + 1);
                names[i] = (i + 1) + ". " + name;
            }

            int selected = settings.GetLevelIndex(settings.DebugLevelNumber);
            EditorGUI.BeginChangeCheck();
            int next = EditorGUILayout.Popup("Preview background", selected, names);
            if (EditorGUI.EndChangeCheck()) SetPreview(next);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Previous")) SetPreview((selected + names.Length - 1) % names.Length);
            if (GUILayout.Button("Next")) SetPreview((selected + 1) % names.Length);
            EditorGUILayout.EndHorizontal();
        }

        private void SetPreview(int index)
        {
            serializedObject.Update();
            serializedObject.FindProperty("OverrideBackground").boolValue = true;
            serializedObject.FindProperty("DebugLevelNumber").intValue = index + 1;
            serializedObject.ApplyModifiedProperties();
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
    }
}
