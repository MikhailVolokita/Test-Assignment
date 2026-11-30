using UnityEditor;
using UnityEngine;

namespace MergeBlast.Editor
{
    [CustomEditor(typeof(BallThemesSettings))]
    public sealed class BallThemesSettingsEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Each theme pairs Normal and Spiked sprites for all 11 color tiers. Debug switches the complete set. Empty slots use the original appearance. White Tint keeps the artwork colors.", MessageType.Info);
            if (!GUILayout.Button("Add theme (11 tiers)")) return;
            serializedObject.Update();
            var themes = serializedObject.FindProperty("Themes");
            int index = themes.arraySize;
            themes.InsertArrayElementAtIndex(index);
            var theme = themes.GetArrayElementAtIndex(index);
            theme.FindPropertyRelative("Name").stringValue = "Theme " + (index + 1);
            var balls = theme.FindPropertyRelative("Balls");
            balls.arraySize = 11;
            for (int i = 0; i < balls.arraySize; i++)
            {
                var appearance = balls.GetArrayElementAtIndex(i);
                appearance.FindPropertyRelative("Nominal").intValue = 1 << (i + 1);
                appearance.FindPropertyRelative("Sprite").objectReferenceValue = null;
                appearance.FindPropertyRelative("SpikedSprite").objectReferenceValue = null;
                appearance.FindPropertyRelative("Tint").colorValue = Color.white;
            }
            theme.isExpanded = true;
            balls.isExpanded = true;
            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomPropertyDrawer(typeof(BallThemesSettings.BallAppearance))]
    public sealed class BallAppearanceDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => EditorGUIUtility.singleLineHeight * 2f + 8f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            position.height = EditorGUIUtility.singleLineHeight;
            var row = EditorGUI.IndentedRect(position);
            int oldIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            float tierWidth = 48f;
            float labelWidth = 48f;
            float tintWidth = 62f;
            EditorGUI.LabelField(new Rect(row.x, row.y, tierWidth, row.height), property.FindPropertyRelative("Nominal").intValue.ToString());
            EditorGUI.LabelField(new Rect(row.x + tierWidth, row.y, labelWidth, row.height), "Normal");
            EditorGUI.PropertyField(new Rect(row.x + tierWidth + labelWidth, row.y, Mathf.Max(20f, row.width - tierWidth - labelWidth - tintWidth - 8f), row.height), property.FindPropertyRelative("Sprite"), GUIContent.none);
            EditorGUI.PropertyField(new Rect(row.xMax - tintWidth, row.y, tintWidth, row.height), property.FindPropertyRelative("Tint"), GUIContent.none);
            row.y += EditorGUIUtility.singleLineHeight + 2f;
            EditorGUI.LabelField(new Rect(row.x + tierWidth, row.y, labelWidth, row.height), "Spiked");
            EditorGUI.PropertyField(new Rect(row.x + tierWidth + labelWidth, row.y, Mathf.Max(20f, row.width - tierWidth - labelWidth - tintWidth - 8f), row.height), property.FindPropertyRelative("SpikedSprite"), GUIContent.none);
            EditorGUI.indentLevel = oldIndent;
            EditorGUI.EndProperty();
        }
    }
}
