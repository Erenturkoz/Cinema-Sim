using UnityEngine;
using L = Cinema.Editor.GreyboxLayout;
using M = Cinema.Editor.GreyboxMaterials;

namespace Cinema.Editor
{
    /// <summary>
    /// Delivered foyer decoration. Nothing stands on a queue slot, a foyer spot or the straight
    /// lines between the entrance, the desks and the doors.
    /// </summary>
    internal static class GreyboxDressing
    {
        private const float PosterY = 1.8f;

        public static void Build()
        {
            Transform root = new GameObject("Dressing").transform;
            // Four separate frames west of the hall door; +Z faces the foyer after the 180-degree turn.
            Poster(root, "Desert", new Vector3(22.6f, PosterY, 15.85f), 180);
            Poster(root, "Space", new Vector3(24.3f, PosterY, 15.85f), 180);
            Poster(root, "Love", new Vector3(26f, PosterY, 15.85f), 180);
            Poster(root, "Monster", new Vector3(27.7f, PosterY, 15.85f), 180);
            Poster(root, "Love", new Vector3(3f, PosterY, .15f), 0);
            Poster(root, "Monster", new Vector3(8f, PosterY, .15f), 0);
            Poster(root, "Desert", new Vector3(19f, PosterY, .15f), 0);
            Poster(root, "Space", new Vector3(25f, PosterY, .15f), 0);
            Poster(root, "Space", new Vector3(.15f, PosterY, 4f), 90);
            Poster(root, "Monster", new Vector3(.15f, PosterY, 12.5f), 90);
            Poster(root, "Love", new Vector3(31.85f, PosterY, 3f), -90);
            Poster(root, "Desert", new Vector3(31.85f, PosterY, 12f), -90);

            // Carpet strip from the entrance to the hall door.
            Flat(root, "CarpetEntrance", new Vector3(L.EntranceX, 0.01f, 7.5f), new Vector3(1.2f, 0.02f, 15f), M.Carpet);
            Flat(root, "CarpetHall", new Vector3((L.EntranceX + L.HallDoorX + 0.6f) * 0.5f, 0.01f, 15f),
                new Vector3(L.HallDoorX + 0.6f - L.EntranceX, 0.02f, 1.2f), M.Carpet);

            var frame = GreyboxFoyer.Part(root, "DoorFrame", new Vector3(L.HallDoorX, 0, L.FoyerDepth));
            GreyboxDoorLining.Build(root, frame);
            GreyboxFoyer.Part(root, "HallSign", new Vector3(L.HallDoorX, 2.7f, 15.85f), 180, CinemaModelAssets.Sign());
            var sign = root.gameObject.AddComponent<Cinema.Game.UpgradeVisual>();
            sign.upgrade = Cinema.Core.Upgrade.Sign;
            var position = new Vector3(L.EntranceX, L.EntranceSignY, L.FacadeZ);
            sign.before = GreyboxFoyer.Part(root, "EntranceSign", position, 180, M.UnlitSign);
            sign.after = GreyboxKit.Empty("Marquee", root, Vector3.zero);
            var facade = sign.after.transform;
            GreyboxFoyer.Part(facade, "EntranceSign", position, 180, CinemaModelAssets.Sign());
            Poster(facade, "Space", new Vector3(L.EntranceX - L.OuterPosterOffset, PosterY, L.FacadeZ), 180);
            Poster(facade, "Monster", new Vector3(L.EntranceX - L.InnerPosterOffset, PosterY, L.FacadeZ), 180);
            Poster(facade, "Love", new Vector3(L.EntranceX + L.InnerPosterOffset, PosterY, L.FacadeZ), 180);
            Poster(facade, "Desert", new Vector3(L.EntranceX + L.OuterPosterOffset, PosterY, L.FacadeZ), 180);
            sign.Apply(false);

            Barrier(root, L.TicketDeskX);
            Barrier(root, L.PopcornX);
            Bench(root, new Vector3(0.7f, 0f, 12.5f));
            Bench(root, new Vector3(31.3f, 0f, 7f));
            Plant(root, new Vector3(1f, 0f, 1f));
            Plant(root, new Vector3(31f, 0f, 1f));
        }

        private static void Poster(Transform root, string film, Vector3 position, float yaw)
        {
            GameObject frame = GreyboxFoyer.Part(root, "PosterFrame", position, yaw);
            Transform visual = frame.transform.Find("Visual");
            Material poster = CinemaModelAssets.Poster(film);
            if (poster == null) throw new System.InvalidOperationException("Missing poster texture: " + film);
            GameObject art = GreyboxModels.Place(visual, "PosterArt", Vector3.zero, poster);
            if (art == null) throw new System.InvalidOperationException("Missing PosterArt");
            art.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            GreyboxKit.SetLayerRecursive(art, L.VisualOnlyLayer);
            GreyboxFoyer.MarkStatic(art);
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
                GreyboxFoyer.CollisionBox("QueuePostCollision", root, new Vector3(x, .5f, z0), new Vector3(.08f, 1f, .08f));
                GreyboxFoyer.CollisionBox("QueuePostCollision", root, new Vector3(x, .5f, z1), new Vector3(.08f, 1f, .08f));
                GreyboxFoyer.CollisionBox("QueueRailCollision", root, new Vector3(x, .9f, (z0 + z1) * .5f), new Vector3(.04f, .04f, z1 - z0));
                // .30-wide bases must leave the original 1.42 m lane width (old .08-wide posts at +/- .75).
                GreyboxFoyer.Part(root, "QueueRope", new Vector3(queueX + Mathf.Sign(side) * .86f, 0, 3.85f));
            }
        }

        private static void Bench(Transform root, Vector3 position)
        {
            GreyboxFoyer.CollisionBox("BenchSeatCollision", root, position + new Vector3(0, .4f, 0), new Vector3(.5f, .08f, 2f));
            GreyboxFoyer.CollisionBox("BenchBaseCollision", root, position + new Vector3(0, .18f, 0), new Vector3(.4f, .36f, 1.8f));
            GreyboxFoyer.Part(root, "Bench", position);
        }

        private static void Plant(Transform root, Vector3 position)
        {
            GameObject plant = GreyboxFoyer.Part(root, "Plant", position);
            var box = plant.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.6f, 0);
            box.size = new Vector3(0.6f, 1.2f, 0.6f);
            var pot = GreyboxKit.Cylinder("BakePot", plant.transform, new Vector3(0, .25f, 0), new Vector3(.5f, .25f, .5f), M.Pot);
            var leaves = GreyboxKit.Sphere("BakeLeaves", plant.transform, new Vector3(0, .9f, 0), new Vector3(.8f, .8f, .8f), M.Leaf);
            GreyboxFoyer.PreserveBakeMesh(pot);
            GreyboxFoyer.PreserveBakeMesh(leaves);
            Object.DestroyImmediate(pot);
            Object.DestroyImmediate(leaves);
        }
    }
}
