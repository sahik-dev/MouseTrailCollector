using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CharacterMovement.Editor
{
    public static class DemoSceneVerificationUtility
    {
        public static GameObject FindObject(Scene scene, string objectName)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < transforms.Length; j++)
                {
                    if (transforms[j].name == objectName)
                        return transforms[j].gameObject;
                }
            }

            return null;
        }

        public static bool RequireObject(Scene scene, string objectName, IList<string> failures, out GameObject gameObject)
        {
            gameObject = FindObject(scene, objectName);
            if (gameObject)
                return true;

            failures.Add($"Missing required scene object '{objectName}'.");
            return false;
        }

        public static bool RequireComponent<T>(GameObject gameObject, string label, IList<string> failures, out T component)
            where T : Component
        {
            component = gameObject ? gameObject.GetComponent<T>() : null;
            if (component)
                return true;

            failures.Add($"{label} is missing required component {typeof(T).Name}.");
            return false;
        }

        public static void AddMissingScriptFailures(Scene scene, IList<string> failures)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < transforms.Length; j++)
                {
                    Component[] components = transforms[j].GetComponents<Component>();
                    for (int k = 0; k < components.Length; k++)
                    {
                        if (!components[k])
                            failures.Add($"Missing script on {GetPath(transforms[j])}.");
                    }
                }
            }
        }

        public static Object GetObjectReference(Object target, string propertyName)
        {
            SerializedProperty property = FindProperty(target, propertyName);
            return property?.objectReferenceValue;
        }

        public static string GetString(Object target, string propertyName)
        {
            SerializedProperty property = FindProperty(target, propertyName);
            return property?.stringValue;
        }

        public static int GetArraySize(Object target, string propertyName)
        {
            SerializedProperty property = FindProperty(target, propertyName);
            return property != null && property.isArray ? property.arraySize : 0;
        }

        public static Object GetArrayObjectReference(Object target, string propertyName, int index)
        {
            SerializedProperty property = FindProperty(target, propertyName);
            if (property == null || !property.isArray || index < 0 || index >= property.arraySize)
                return null;

            return property.GetArrayElementAtIndex(index).objectReferenceValue;
        }

        public static bool GetBool(Object target, string propertyName)
        {
            SerializedProperty property = FindProperty(target, propertyName);
            return property != null && property.boolValue;
        }

        public static float GetFloat(Object target, string propertyName)
        {
            SerializedProperty property = FindProperty(target, propertyName);
            return property?.floatValue ?? 0f;
        }

        public static string GetPath(Transform transform)
        {
            if (!transform)
                return "<null>";

            string path = transform.name;
            Transform parent = transform.parent;
            while (parent)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }

            return path;
        }

        private static SerializedProperty FindProperty(Object target, string propertyName)
        {
            if (!target)
                return null;

            SerializedObject serializedObject = new SerializedObject(target);
            return serializedObject.FindProperty(propertyName);
        }
    }
}
