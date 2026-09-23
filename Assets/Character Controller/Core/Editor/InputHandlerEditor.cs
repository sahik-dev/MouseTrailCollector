using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CharacterMovement;

namespace CharacterMovement.Editor
{
    [CustomEditor(typeof(InputHandler))]
    public class InputHandlerEditor : UnityEditor.Editor
    {
        private readonly Dictionary<InputExtensionModule, bool> _foldouts = new();

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var handler = (InputHandler)target;
            var extensions = handler.GetComponents<InputExtensionModule>();
            if (extensions.Length == 0) return;

            EditorGUILayout.Space(8);

            var headerStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 11 };
            EditorGUILayout.LabelField("Input Extensions", headerStyle);
            EditorGUILayout.Space(2);

            foreach (var extension in extensions)
            {
                if (!_foldouts.ContainsKey(extension))
                    _foldouts[extension] = true;

                string typeName = extension.GetType().Name;
                string label = ObjectNames.NicifyVariableName(typeName);

                _foldouts[extension] = EditorGUILayout.Foldout(
                    _foldouts[extension],
                    label,
                    true,
                    EditorStyles.foldoutHeader);

                var descriptionStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    wordWrap = true,
                    normal = { textColor = new Color(0.6f, 0.6f, 0.6f) }
                };

                EditorGUI.indentLevel++;
                EditorGUILayout.LabelField(
                    "This extension reads actions from maps assigned to InputHandler assets.",
                    descriptionStyle);
                EditorGUI.indentLevel--;

                if (!_foldouts[extension])
                {
                    EditorGUILayout.Space(2);
                    continue;
                }

                EditorGUI.indentLevel++;

                var serializedExtension = new SerializedObject(extension);
                serializedExtension.Update();

                var property = serializedExtension.GetIterator();
                property.NextVisible(true);
                while (property.NextVisible(false))
                    EditorGUILayout.PropertyField(property, true);

                serializedExtension.ApplyModifiedProperties();
                EditorGUI.indentLevel--;
                EditorGUILayout.Space(4);
            }
        }
    }
}
