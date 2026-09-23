using System;
using UnityEditor;
using UnityEngine;

namespace CharacterMovement.Editor
{
    internal static class CharacterControllerSetupWizardUtility
    {
        public static bool HasFpsAddOn()
        {
            return AssetDatabase.IsValidFolder("Assets/Character Controller/FPSFirstPerson")
                && FindType("CharacterMovement.FPS.FPSModule") != null;
        }

        public static Component EnsureComponentByTypeName(GameObject gameObject, string typeName)
        {
            Type type = FindType(typeName);
            if (type == null || !typeof(Component).IsAssignableFrom(type))
            {
                Debug.LogWarning($"[Motion Core Setup Wizard] Could not find component type '{typeName}'. Is the FPS add-on imported?");
                return null;
            }

            Component existing = gameObject.GetComponent(type);
            return existing ? existing : Undo.AddComponent(gameObject, type);
        }

        public static Component FindComponentByTypeName(GameObject gameObject, string typeName)
        {
            Type type = FindType(typeName);
            return type != null ? gameObject.GetComponent(type) : null;
        }

        public static bool EnsureTag(string tag)
        {
            try
            {
                GameObject.FindGameObjectsWithTag(tag);
                return true;
            }
            catch (UnityException)
            {
                return false;
            }
        }

        public static LayerMask LayerMaskField(string label, LayerMask selected)
        {
            string[] layerNames = new string[32];
            for (int i = 0; i < layerNames.Length; i++)
            {
                string layerName = LayerMask.LayerToName(i);
                layerNames[i] = string.IsNullOrEmpty(layerName) ? $"Layer {i}" : layerName;
            }

            selected.value = EditorGUILayout.MaskField(label, selected.value, layerNames);
            return selected;
        }

        private static Type FindType(string typeName)
        {
            Type type = Type.GetType(typeName + ", CharacterMovement.FPS");
            if (type != null)
                return type;

            type = Type.GetType(typeName + ", CharacterMovement.Core");
            if (type != null)
                return type;

            foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(typeName);
                if (type != null)
                    return type;
            }

            return null;
        }
    }
}
