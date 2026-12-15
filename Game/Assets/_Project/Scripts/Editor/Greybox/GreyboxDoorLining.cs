using System.Linq;
using UnityEditor;
using Unity.Collections;
using UnityEngine;

namespace Cinema.Editor
{
    /// <summary>The delivered frame has front/back trim but no jamb lining through the .30 m wall thickness.</summary>
    internal static class GreyboxDoorLining
    {
        private const string MeshPath = "Assets/_Project/Art/Generated/DoorLining.asset";

        public static void Build(Transform parent, GameObject frame)
        {
            Vector2 wood = SampleFrameWood(frame);
            var root = GreyboxKit.Empty("DoorLining", parent, Vector3.zero);
            var visual = GreyboxKit.Empty("Visual", root.transform, Vector3.zero).transform;
            const float thickness = .002f;
            float left = GreyboxLayout.HallDoorX - GreyboxLayout.DoorWidth / 2;
            float right = GreyboxLayout.HallDoorX + GreyboxLayout.DoorWidth / 2;
            Material material = CinemaModelAssets.Props();
            Mesh mesh = null;
            void Panel(string name, Vector3 center, Vector3 size)
            {
                var panel = GreyboxKit.Box(name, visual, center, size, material, false);
                if (mesh == null)
                {
                    var cube = panel.GetComponent<MeshFilter>().sharedMesh;
                    mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
                    if (mesh == null)
                    {
                        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(MeshPath));
                        mesh = Object.Instantiate(cube);
                        mesh.name = "DoorLining";
                        AssetDatabase.CreateAsset(mesh, MeshPath);
                    }
                    // A sampled UV from the actual frame, independent of texture dimensions or palette colour indices.
                    mesh.uv = Enumerable.Repeat(wood, mesh.vertexCount).ToArray();
                    EditorUtility.SetDirty(mesh);
                }
                panel.GetComponent<MeshFilter>().sharedMesh = mesh;
                GreyboxKit.SetLayerRecursive(panel, GreyboxLayout.VisualOnlyLayer);
                GreyboxFoyer.MarkStatic(panel);
            }
            Panel("LeftJamb", new Vector3(left + thickness / 2, 1.1f, 16), new Vector3(thickness, 2.2f, .30f));
            Panel("RightJamb", new Vector3(right - thickness / 2, 1.1f, 16), new Vector3(thickness, 2.2f, .30f));
            Panel("Header", new Vector3(30, 2.2f - thickness / 2, 16), new Vector3(1.2f, thickness, .30f));
        }

        private static Vector2 SampleFrameWood(GameObject frame)
        {
            var ray = new Ray(new Vector3(30.655f, 1.1f, 15), Vector3.forward);
            foreach (var filter in frame.GetComponentsInChildren<MeshFilter>())
            {
                var probe = filter.gameObject.AddComponent<MeshCollider>();
                try
                {
                    probe.sharedMesh = filter.sharedMesh;
                    Physics.SyncTransforms();
                    if (probe.Raycast(ray, out var hit, 2))
                    {
                        // Editor snapshot access also works for imported, non-readable meshes.
                        using (var snapshot = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh))
                        {
                            var data = snapshot[0];
                            if (data.subMeshCount != 1) throw new System.InvalidOperationException("DoorFrame must use its one shared props material.");
                            using (var uv = new NativeArray<Vector2>(data.vertexCount, Allocator.Temp))
                            using (var indices = new NativeArray<int>(data.GetSubMesh(0).indexCount, Allocator.Temp))
                            {
                                data.GetUVs(0, uv);
                                data.GetIndices(indices, 0);
                                int triangle = hit.triangleIndex * 3;
                                Vector3 b = hit.barycentricCoordinate;
                                return uv[indices[triangle]] * b.x + uv[indices[triangle + 1]] * b.y + uv[indices[triangle + 2]] * b.z;
                            }
                        }
                    }
                }
                finally { Object.DestroyImmediate(probe); }
            }
            throw new System.InvalidOperationException("Cannot sample DoorFrame wood for the doorway lining.");
        }
    }
}
