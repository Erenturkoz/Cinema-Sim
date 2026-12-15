using UnityEngine;
using L = Cinema.Editor.GreyboxLayout;

namespace Cinema.Editor
{
    /// <summary>Delivered foyer looks, isolated from collision and the existing navigation bake geometry.</summary>
    internal static class GreyboxFoyer
    {
        private static Transform bakeProxies;

        public static GameObject Part(Transform parent, string model, Vector3 position, float yaw = 0, Material material = null)
        {
            var root = GreyboxKit.Empty(model + "Placement", parent, position);
            var visual = GreyboxKit.Empty("Visual", root.transform, Vector3.zero).transform;
            material = material ?? CinemaModelAssets.Props();
            if (material == null) throw new System.InvalidOperationException("Missing CinemaProps material for " + model);
            GameObject part = GreyboxModels.Place(visual, model, Vector3.zero, material);
            if (part == null)
                throw new System.InvalidOperationException("Missing or invalid foyer model: " + model);
            part.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            GreyboxKit.SetLayerRecursive(visual.gameObject, L.VisualOnlyLayer);
            MarkStatic(root);
            return root;
        }

        public static void MarkStatic(GameObject root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.isStatic = true;
        }

        /// <summary>Keep the old box collider and feed its former render mesh to the bake, then discard that mesh.</summary>
        public static GameObject CollisionBox(string name, Transform parent, Vector3 center, Vector3 size)
        {
            GameObject box = GreyboxKit.Box(name, parent, center, size, GreyboxMaterials.Concrete, true);
            PreserveBakeMesh(box);
            return box;
        }

        public static void PreserveBakeMesh(GameObject oldShape)
        {
            if (bakeProxies == null) bakeProxies = new GameObject("NavigationBakeProxies").transform;
            var proxy = new GameObject("BakeOnly");
            proxy.transform.SetParent(bakeProxies, false);
            proxy.transform.SetPositionAndRotation(oldShape.transform.position, oldShape.transform.rotation);
            proxy.transform.localScale = oldShape.transform.lossyScale;
            proxy.AddComponent<MeshFilter>().sharedMesh = oldShape.GetComponent<MeshFilter>().sharedMesh;
            proxy.AddComponent<MeshRenderer>().sharedMaterial = GreyboxMaterials.Concrete;
            Object.DestroyImmediate(oldShape.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(oldShape.GetComponent<MeshFilter>());
        }

        public static void RemoveBakeProxies()
        {
            if (bakeProxies != null) Object.DestroyImmediate(bakeProxies.gameObject);
            bakeProxies = null;
        }

        public static void SwitchBakeSources(Transform root)
        {
            void Box(Vector3 center, Vector3 size)
            {
                var shape = GreyboxKit.Box("BakeSwitch", root, center, size, GreyboxMaterials.Switch, false);
                PreserveBakeMesh(shape);
                Object.DestroyImmediate(shape);
            }
            Box(new Vector3(0, .1f, 0), new Vector3(.15f, .25f, .04f));
            Box(new Vector3(0, .12f, .03f), new Vector3(.05f, .1f, .04f));
        }
    }
}
