using UnityEditor;
using UnityEngine;

namespace MergeBlast.Editor
{
    [CustomEditor(typeof(CannonView))]
    public sealed class CannonViewEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var view = (CannonView)target;
            serializedObject.Update();
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField("Script", MonoScript.FromMonoBehaviour(view), typeof(MonoScript), false);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Skin Preview", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Current Skin", view.SkinName ?? "Default");
            var overrideProperty = serializedObject.FindProperty("overrideSkin");
            var levelProperty = serializedObject.FindProperty("skinNumber");
            EditorGUI.BeginChangeCheck();
            int selected = EditorGUILayout.IntSlider("Skin Level", view.SkinLevel, 1, view.SkinCount);
            bool changed = EditorGUI.EndChangeCheck();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Previous")) { selected = (view.SkinLevel + view.SkinCount - 2) % view.SkinCount + 1; changed = true; }
            if (GUILayout.Button("Next")) { selected = view.SkinLevel % view.SkinCount + 1; changed = true; }
            EditorGUILayout.EndHorizontal();
            if (changed)
            {
                overrideProperty.boolValue = true;
                levelProperty.intValue = selected;
            }
            EditorGUILayout.PropertyField(overrideProperty, new GUIContent("Override Game Skin"));
            bool reset = GUILayout.Button("Use Default Skin");
            if (reset) overrideProperty.boolValue = false;
            EditorGUILayout.Space();
            DrawPropertiesExcluding(serializedObject, "m_Script", "overrideSkin", "skinNumber");
            if (serializedObject.ApplyModifiedProperties() || changed || reset)
            {
                if (reset) view.UseDefaultSkin();
                else view.RefreshAppearance();
                EditorUtility.SetDirty(view);
                EditorApplication.QueuePlayerLoopUpdate();
                SceneView.RepaintAll();
            }
            EditorGUILayout.HelpBox("Preview works in the scene and Prefab Mode. Set the visual size with the Visual child Transform scale in the prefab. This scale is preserved when skins change. Muzzle positions follow the scale; HitRadius remains a separate gameplay setting. Child part sizes come from CannonSettings.", MessageType.Info);
        }
    }
}
