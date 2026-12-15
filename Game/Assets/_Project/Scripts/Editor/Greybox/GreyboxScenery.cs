using UnityEngine;
using UnityEngine.Rendering;
using L = Cinema.Editor.GreyboxLayout;
using M = Cinema.Editor.GreyboxMaterials;

namespace Cinema.Editor
{
    /// <summary>Floors, walls, steps, shelf and lights of the greybox cinema.</summary>
    internal static class GreyboxScenery
    {
        private static Transform env;

        public static void Configure()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.26f, 0.25f, 0.29f);
            RenderSettings.fog = false;
        }

        public static void BuildShell()
        {
            env = new GameObject("Environment").transform;

            Slab("SidewalkFloor", -4, -12, 36, 0, 0, M.Sidewalk);
            Slab("FoyerFloor", 0, 0, L.FoyerWidth, L.FoyerDepth, 0, M.FoyerFloor);
            Slab("DepotFloor", 0, L.FoyerDepth, L.DepotRight, L.DepotTop, 0, M.Concrete);
            Slab("ProjectionFloor", L.DepotRight, L.FoyerDepth, L.ProjectionRight, L.ProjectionTop, 0, M.Concrete);
            Slab("HallLanding", L.HallLeft, L.FoyerDepth, L.HallRight, L.FoyerDepth + L.LandingDepth, 0, M.HallFloor);
            for (int row = 0; row < L.Rows; row++)
                Slab($"HallRow{row}", L.HallLeft, L.RowMinZ(row), L.HallRight, L.RowMinZ(row) + L.RowDepth, L.RowTop(row), M.HallFloor);
            Slab("HallPit", L.HallLeft, L.PitMinZ, L.HallRight, L.HallTop, L.PitTop, M.HallFloor);

            float eHalf = L.EntranceWidth * 0.5f;
            float dHalf = L.DoorWidth * 0.5f;
            // South wall with the open entrance.
            WallX("SouthWallA", 0, L.EntranceX - eHalf, 0);
            WallX("SouthWallB", L.EntranceX + eHalf, L.FoyerWidth, 0);
            // West and east outer walls.
            WallZ("WestWall", 0, 0, L.DepotTop);
            WallZ("EastWall", L.FoyerWidth, 0, L.HallTop);
            // Foyer north wall with depot, projection and hall doorways.
            float z = L.FoyerDepth;
            WallX("FoyerNorthA", 0, L.DepotDoorX - dHalf, z);
            WallX("FoyerNorthB", L.DepotDoorX + dHalf, L.ProjectionDoorX - dHalf, z);
            WallX("FoyerNorthC", L.ProjectionDoorX + dHalf, L.HallDoorX - dHalf, z);
            WallX("FoyerNorthD", L.HallDoorX + dHalf, L.FoyerWidth, z);
            // Depot and projection room.
            WallX("DepotNorth", 0, L.DepotRight, L.DepotTop);
            WallZ("DepotEast", L.DepotRight, L.FoyerDepth, L.ProjectionTop);
            WallX("ProjectionNorth", L.DepotRight, L.ProjectionRight, L.ProjectionTop);
            // Hall west wall with a window into the projection room, then hall north wall.
            WallZ("HallWestA", L.HallLeft, L.FoyerDepth, 21f);
            WallZ("HallWestWindowBottom", L.HallLeft, 21f, 23f, L.WallBottom, 1.8f);
            WallZ("HallWestWindowTop", L.HallLeft, 21f, 23f, 2.7f, L.WallHeight);
            WallZ("HallWestB", L.HallLeft, 23f, L.HallTop);
            WallX("HallNorth", L.HallLeft, L.HallRight, L.HallTop);

            // Lintels above every doorway, so the openings are exactly DoorHeight tall.
            Lintel("EntranceLintel", L.EntranceX, L.EntranceWidth, 0f);
            Lintel("DepotLintel", L.DepotDoorX, L.DoorWidth, z);
            Lintel("ProjectionLintel", L.ProjectionDoorX, L.DoorWidth, z);
            Lintel("HallLintel", L.HallDoorX, L.DoorWidth, z);

            BuildCeilings();
            GreyboxDressing.Build();
            GreyboxHall.Build(env);
            BuildInvisibleWalls();

            // Tool shelf in the depot.
            // Preserve the old collider and bake source, with the open face looking into the depot.
            GreyboxFoyer.CollisionBox("ToolShelf", env, new Vector3(3.5f, .5f, 23.55f), new Vector3(5.2f, 1f, .6f));
            GreyboxFoyer.Part(env, "ToolShelf", new Vector3(3.5f, 0, 23.55f), 180);
        }

        private static void Lintel(string name, float centerX, float width, float z)
        {
            WallX(name, centerX - width * 0.5f, centerX + width * 0.5f, z, L.DoorHeight, L.WallHeight);
        }

        /// <summary>Ceilings are looks only: no collider, and on the Ignore Raycast layer so the NavMesh bake skips them.</summary>
        private static void BuildCeilings()
        {
            Transform root = GreyboxKit.Empty("Ceilings", env, Vector3.zero).transform;
            float y = L.WallHeight + L.CeilingThickness * 0.5f;
            Ceiling(root, "FoyerCeiling", 0, 0, L.FoyerWidth, L.FoyerDepth, y);
            Ceiling(root, "DepotCeiling", 0, L.FoyerDepth, L.DepotRight, L.DepotTop, y);
            Ceiling(root, "ProjectionCeiling", L.DepotRight, L.FoyerDepth, L.ProjectionRight, L.ProjectionTop, y);
            Ceiling(root, "HallCeiling", L.HallLeft, L.FoyerDepth, L.HallRight, L.HallTop, y, M.HallCeiling);
            GreyboxKit.SetLayerRecursive(root.gameObject, L.VisualOnlyLayer);
        }

        private static void Ceiling(Transform root, string name, float x0, float z0, float x1, float z1, float y, Material material = null)
        {
            GreyboxKit.Box(name, root, new Vector3((x0 + x1) * 0.5f, y, (z0 + z1) * 0.5f),
                new Vector3(x1 - x0 + L.WallThickness, L.CeilingThickness, z1 - z0 + L.WallThickness), material ?? M.Ceiling, false);
        }

        /// <summary>Colliders only: keep the player on the sidewalk and out of the void around the building.</summary>
        private static void BuildInvisibleWalls()
        {
            Transform root = GreyboxKit.Empty("InvisibleWalls", env, Vector3.zero).transform;
            Barrier(root, "SidewalkWest", new Vector3(-4.5f, 1f, -6f), new Vector3(1f, 6f, 12f));
            Barrier(root, "SidewalkEast", new Vector3(36.5f, 1f, -6f), new Vector3(1f, 6f, 12f));
            Barrier(root, "SidewalkSouth", new Vector3(16f, 1f, -12.5f), new Vector3(42f, 6f, 1f));
            Barrier(root, "SidewalkNorthWest", new Vector3(-2f, 1f, 0.5f), new Vector3(4f, 6f, 1f));
            Barrier(root, "SidewalkNorthEast", new Vector3(34f, 1f, 0.5f), new Vector3(4f, 6f, 1f));
        }

        private static void Barrier(Transform root, string name, Vector3 center, Vector3 size)
        {
            GameObject go = GreyboxKit.Box(name, root, center, size, M.Concrete, true);
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
        }

        public static Light[] BuildLights()
        {
            var root = new GameObject("Lights").transform;
            var foyer = GreyboxKit.Empty("FoyerLights", root, Vector3.zero).transform;
            foreach (var p in new[] { (5f, 6f), (16f, 6f), (27f, 6f), (5f, 13f), (16f, 13f), (27f, 13f) })
                PointLight("FoyerLight", foyer, new Vector3(p.Item1, 3.4f, p.Item2), new Color(1f, 0.74f, 0.42f), 6.0f, 14f);
            var hall = GreyboxKit.Empty("HallLights", root, Vector3.zero).transform;
            foreach (var p in new[] { (20f, 22f), (28f, 22f), (20f, 30f), (28f, 30f) })
                PointLight("HallLight", hall, new Vector3(p.Item1, 3.4f, p.Item2), new Color(1f, 0.95f, 0.88f), 18f, 14f);
            PointLight("DepotLight", root, new Vector3(3.5f, 3.2f, 20f), new Color(1f, 0.95f, 0.85f), 1.8f, 9f);
            PointLight("ProjectionLight", root, new Vector3(11.5f, 3.2f, 21f), new Color(1f, 0.95f, 0.85f), 1.8f, 9f);
            PointLight("StreetLight", root, new Vector3(L.EntranceX, 4f, -4f), new Color(1f, 0.85f, 0.6f), 4.0f, 14f);
            return hall.GetComponentsInChildren<Light>();
        }

        private static void PointLight(string name, Transform parent, Vector3 position, Color color, float intensity, float range)
        {
            GameObject go = GreyboxKit.Empty(name, parent, position);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private static void Slab(string name, float x0, float z0, float x1, float z1, float top, Material material)
        {
            GreyboxKit.Box(name, env, new Vector3((x0 + x1) * 0.5f, top - 0.5f, (z0 + z1) * 0.5f),
                new Vector3(x1 - x0, 1f, z1 - z0), material, true);
        }

        private static void WallX(string name, float x0, float x1, float z, float y0 = L.WallBottom, float y1 = L.WallHeight)
        {
            float t = L.WallThickness;
            GreyboxKit.Box(name, env, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z),
                new Vector3(x1 - x0, y1 - y0, t), M.Wall, true);
        }

        private static void WallZ(string name, float x, float z0, float z1, float y0 = L.WallBottom, float y1 = L.WallHeight)
        {
            float t = L.WallThickness;
            GreyboxKit.Box(name, env, new Vector3(x, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(t, y1 - y0, z1 - z0 + t), M.Wall, true);
        }
    }
}
