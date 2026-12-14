using UnityEditor;
using UnityEngine;

namespace Cinema.Editor
{
    /// <summary>Puts a delivered model where a greybox shape was, or leaves the shape when the model is missing or invalid.</summary>
    public static class GreyboxModels
    {
        /// <summary>The imported model of this name, or null when it is not in the project or fails validation. Warnings (a missing clip) do not stop it.</summary>
        public static GameObject Load(string assetName)
        {
            AssetSpec spec = VisualImporter.Find(assetName);
            return spec == null ? null : Load(spec);
        }

        public static GameObject Load(AssetSpec spec, string root = VisualImporter.Root)
        {
            if (spec.Kind != AssetKind.Model) return null;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(VisualImporter.ProjectPath(spec, root));
            if (model == null) return null;
            var warnings = new System.Collections.Generic.List<string>();
            var problems = VisualImporter.Validate(model, spec, warnings);
            if (problems.Count == 0)
            {
                if (warnings.Count > 0) Debug.LogWarning($"[Cinema] {spec.Name} used with warnings: {string.Join("; ", warnings)}");
                return model;
            }
            Debug.LogWarning($"[Cinema] {spec.Name} not used, the box stays: {string.Join("; ", problems)}");
            return null;
        }

        public static bool Exists(string assetName) => Load(assetName) != null;

        /// <summary>Adds the model as a child at a local position. Returns null (nothing changes) when there is no usable model.</summary>
        public static GameObject Place(Transform parent, string assetName, Vector3 localPosition, Material material = null)
        {
            GameObject model = Load(assetName);
            return model == null ? null : Place(parent, model, localPosition, material);
        }

        public static GameObject Place(Transform parent, GameObject model, Vector3 localPosition, Material material = null)
        {
            GameObject instance = EditorUtility.IsPersistent(model)
                ? (GameObject)PrefabUtility.InstantiatePrefab(model)
                : Object.Instantiate(model);
            instance.name = model.name.Replace("(Clone)", "");
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            if (material != null)
                foreach (Renderer r in instance.GetComponentsInChildren<Renderer>()) r.sharedMaterial = material;
            return instance;
        }

        /// <summary>Replaces everything under the Visual with the model. Collider, scripts and the root stay untouched.</summary>
        public static bool Swap(Transform visual, string assetName, Material material = null)
        {
            GameObject model = Load(assetName);
            return model != null && Swap(visual, model, material);
        }

        public static bool Swap(Transform visual, GameObject model, Material material = null)
        {
            for (int i = visual.childCount - 1; i >= 0; i--) Object.DestroyImmediate(visual.GetChild(i).gameObject);
            Place(visual, model, Vector3.zero, material);
            return true;
        }
    }
}
