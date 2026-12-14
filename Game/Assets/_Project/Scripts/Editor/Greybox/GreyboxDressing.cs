using UnityEngine;
using L = Cinema.Editor.GreyboxLayout;
using M = Cinema.Editor.GreyboxMaterials;

namespace Cinema.Editor
{
    /// <summary>
    /// Cheap foyer decoration from primitives. Nothing stands on a queue slot, a foyer spot or the straight
    /// lines between the entrance, the desks and the doors.
    /// </summary>
    internal static class GreyboxDressing
    {
        private const float PosterY = 1.8f;

        public static void Build()
        {
            Transform root = new GameObject("Dressing").transform;
            Material[] colors = { M.PosterRed, M.PosterBlue, M.PosterGreen, M.PosterYellow };

            // Posters: plain coloured panels on the foyer walls. Looks only.
            Poster(root, colors[0], new Vector3(8f, PosterY, 15.83f), false);
            Poster(root, colors[1], new Vector3(17f, PosterY, 15.83f), false);
            Poster(root, colors[2], new Vector3(21f, PosterY, 15.83f), false);
            Poster(root, colors[3], new Vector3(25f, PosterY, 15.83f), false);
            Poster(root, colors[1], new Vector3(3f, PosterY, 0.17f), false);
            Poster(root, colors[2], new Vector3(8f, PosterY, 0.17f), false);
            Poster(root, colors[3], new Vector3(19f, PosterY, 0.17f), false);
            Poster(root, colors[0], new Vector3(25f, PosterY, 0.17f), false);
            Poster(root, colors[0], new Vector3(0.17f, PosterY, 4f), true);
            Poster(root, colors[2], new Vector3(0.17f, PosterY, 12.5f), true);
            Poster(root, colors[1], new Vector3(31.83f, PosterY, 3f), true);
            Poster(root, colors[3], new Vector3(31.83f, PosterY, 12f), true);

            // Carpet strip from the entrance to the hall door.
            Flat(root, "CarpetEntrance", new Vector3(L.EntranceX, 0.01f, 7.5f), new Vector3(1.2f, 0.02f, 15f), M.Carpet);
            Flat(root, "CarpetHall", new Vector3((L.EntranceX + L.HallDoorX + 0.6f) * 0.5f, 0.01f, 15f),
                new Vector3(L.HallDoorX + 0.6f - L.EntranceX, 0.02f, 1.2f), M.Carpet);

            // "Screen" sign above the hall door: dark panel with a softly glowing face, no text.
            Flat(root, "SignFrame", new Vector3(L.HallDoorX, 2.7f, 15.78f), new Vector3(1.4f, 0.5f, 0.08f), M.SignDark);
            Flat(root, "SignGlow", new Vector3(L.HallDoorX, 2.7f, 15.73f), new Vector3(1.2f, 0.3f, 0.06f), M.SignGlow);

            Barrier(root, L.TicketDeskX);
            Barrier(root, L.PopcornX);
            Bench(root, new Vector3(0.7f, 0f, 12.5f));
            Bench(root, new Vector3(31.3f, 0f, 7f));
            Plant(root, new Vector3(1f, 0f, 1f));
            Plant(root, new Vector3(31f, 0f, 1f));
        }

        private static void Poster(Transform root, Material material, Vector3 position, bool onSideWall)
        {
            Vector3 size = onSideWall ? new Vector3(0.04f, 1.7f, 1.2f) : new Vector3(1.2f, 1.7f, 0.04f);
            Flat(root, "Poster", position, size, material);
        }

        private static void Flat(Transform root, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject go = GreyboxKit.Box(name, root, position, size, material, false);
            go.layer = L.VisualOnlyLayer;
        }

        /// <summary>Two rail lines beside a queue, open at both ends so people can walk in and out.</summary>
        private static void Barrier(Transform root, float queueX)
        {
            const float z0 = 1.5f, z1 = 6.2f, half = 0.75f;
            foreach (float side in new[] { -half, half })
            {
                float x = queueX + side;
                GreyboxKit.Box("Post", root, new Vector3(x, 0.5f, z0), new Vector3(0.08f, 1f, 0.08f), M.Barrier, true);
                GreyboxKit.Box("Post", root, new Vector3(x, 0.5f, z1), new Vector3(0.08f, 1f, 0.08f), M.Barrier, true);
                GreyboxKit.Box("Rail", root, new Vector3(x, 0.9f, (z0 + z1) * 0.5f), new Vector3(0.04f, 0.04f, z1 - z0), M.Barrier, true);
            }
        }

        private static void Bench(Transform root, Vector3 position)
        {
            GreyboxKit.Box("BenchSeat", root, position + new Vector3(0, 0.4f, 0), new Vector3(0.5f, 0.08f, 2f), M.Wood, true);
            GreyboxKit.Box("BenchBase", root, position + new Vector3(0, 0.18f, 0), new Vector3(0.4f, 0.36f, 1.8f), M.Desk, true);
        }

        private static void Plant(Transform root, Vector3 position)
        {
            GameObject plant = GreyboxKit.Empty("Plant", root, position);
            var box = plant.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.6f, 0);
            box.size = new Vector3(0.6f, 1.2f, 0.6f);
            GreyboxKit.Cylinder("Pot", plant.transform, new Vector3(0, 0.25f, 0), new Vector3(0.5f, 0.25f, 0.5f), M.Pot);
            GreyboxKit.Sphere("Leaves", plant.transform, new Vector3(0, 0.9f, 0), new Vector3(0.8f, 0.8f, 0.8f), M.Leaf);
        }
    }
}
