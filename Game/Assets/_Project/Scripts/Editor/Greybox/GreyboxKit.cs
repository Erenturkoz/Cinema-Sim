using UnityEditor;
using UnityEngine;

namespace Cinema.Editor
{
    /// <summary>Small helpers for building greybox objects from code.</summary>
    internal static class GreyboxKit
    {
        public static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material, bool collider)
        {
            return Primitive(PrimitiveType.Cube, name, parent, center, size, material, collider);
        }

        public static GameObject Cylinder(string name, Transform parent, Vector3 center, Vector3 size, Material material)
        {
            return Primitive(PrimitiveType.Cylinder, name, parent, center, size, material, false);
        }

        public static GameObject Capsule(string name, Transform parent, Vector3 center, Vector3 size, Material material)
        {
            return Primitive(PrimitiveType.Capsule, name, parent, center, size, material, false);
        }

        public static GameObject Sphere(string name, Transform parent, Vector3 center, Vector3 size, Material material)
        {
            return Primitive(PrimitiveType.Sphere, name, parent, center, size, material, false);
        }

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 center, Vector3 size, Material material, bool collider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Collider existing = go.GetComponent<Collider>();
            if (!collider || type != PrimitiveType.Cube)
                Object.DestroyImmediate(existing);
            return go;
        }

        public static GameObject Empty(string name, Transform parent, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go;
        }

        public static void SetLayerRecursive(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Transform child in root.transform) SetLayerRecursive(child.gameObject, layer);
        }

        public static void SetField(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetEnum(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).enumValueIndex = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetVector(Object target, string field, Vector3 value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).vector3Value = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetObjectArray<T>(Object target, string field, T[] values) where T : Object
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
