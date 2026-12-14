using UnityEngine;
using L = Cinema.Editor.GreyboxLayout;
using M = Cinema.Editor.GreyboxMaterials;

namespace Cinema.Editor
{
    /// <summary>
    /// The look of the hall inside: dark matt surfaces as thin cladding on the inner wall faces (the foyer and projection room keep
    /// the plain wall colour because those walls are shared), sound panels and thin wall lights. Looks only: no colliders, and the
    /// NavMesh bake and ray casts skip all of it.
    /// </summary>
    internal static class GreyboxHall
    {
        private const float Skin = 0.02f;
        private const float Bottom = -1.0f;      // the pit floor; lower parts are hidden in the floor slabs anyway
        private const float PanelY = 1.0f;
        private const float LightY = 2.2f;
        private const float WallLightIntensity = 2.2f;
        private const float WallLightRange = 7f;

        public static void Build(Transform env)
        {
            Transform root = GreyboxKit.Empty("HallLook", env, Vector3.zero).transform;
            float top = L.WallHeight;
            float west = L.HallLeft + L.WallThickness * 0.5f, east = L.HallRight - L.WallThickness * 0.5f;
            float south = L.FoyerDepth + L.WallThickness * 0.5f, north = L.HallTop - L.WallThickness * 0.5f;
            float dHalf = L.DoorWidth * 0.5f;

            // West wall: the window into the projection room stays open.
            ZStrip(root, "CladWestA", west, south, 21f, Bottom, top);
            ZStrip(root, "CladWestWindowBottom", west, 21f, 23f, Bottom, 1.8f);
            ZStrip(root, "CladWestWindowTop", west, 21f, 23f, 2.7f, top);
            ZStrip(root, "CladWestB", west, 23f, north, Bottom, top);
            ZStrip(root, "CladEast", east, south, north, Bottom, top, -1);
            // North (screen) wall and south wall with the doorway.
            XStrip(root, "CladNorth", north, west, east, Bottom, top, -1);
            XStrip(root, "CladSouthA", south, west, L.HallDoorX - dHalf, 0f, top);
            XStrip(root, "CladSouthB", south, L.HallDoorX + dHalf, east, 0f, top);
            XStrip(root, "CladSouthLintel", south, L.HallDoorX - dHalf, L.HallDoorX + dHalf, L.DoorHeight, top);

            Material props = CinemaModelAssets.Props();
            Material glow = CinemaModelAssets.WallLight();
            if (props == null) return;
            Quaternion eastTurn = Quaternion.Euler(0, -90, 0), westTurn = Quaternion.Euler(0, 90, 0);
            for (float z = 18f; z <= 34f; z += 2f)
            {
                Wall(root, "HallPanel", props, new Vector3(east, PanelY, z), eastTurn);
                if (Mathf.Abs(z - 22f) > 0.01f) Wall(root, "HallPanel", props, new Vector3(west, PanelY, z), westTurn);
            }
            if (glow == null) return;
            foreach (float z in new[] { 21f, 25f, 29f, 33f })
            {
                Wall(root, "HallWallLight", glow, new Vector3(L.HallRight - 0.23f, LightY, z), eastTurn);
                Source(root, new Vector3(L.HallRight - 1.0f, LightY, z));
            }
            foreach (float z in new[] { 19f, 25f, 29f, 33f })
            {
                Wall(root, "HallWallLight", glow, new Vector3(L.HallLeft + 0.23f, LightY, z), westTurn);
                Source(root, new Vector3(L.HallLeft + 1.0f, LightY, z));
            }
        }

        /// <summary>
        /// The wall lights really shine, a little, and stay on while a film runs (the light switch only owns the house lights).
        /// Dark surfaces take almost everything away, so without these the aisles would be black during a film.
        /// </summary>
        private static void Source(Transform root, Vector3 position)
        {
            var go = GreyboxKit.Empty("WallLightSource", root, position);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.95f, 0.88f);
            light.intensity = WallLightIntensity;
            light.range = WallLightRange;
            light.shadows = LightShadows.None;
        }

        private static void Wall(Transform root, string model, Material material, Vector3 position, Quaternion rotation)
        {
            GameObject go = GreyboxModels.Place(root, model, position, material);
            if (go == null) return;
            go.transform.SetPositionAndRotation(position, rotation);
            GreyboxKit.SetLayerRecursive(go, L.VisualOnlyLayer);
        }

        /// <summary>A thin slab against a wall that runs along z; inward is +1 for a west wall and -1 for an east wall.</summary>
        private static void ZStrip(Transform root, string name, float faceX, float z0, float z1, float y0, float y1, float inward = 1)
        {
            Flat(root, name, new Vector3(faceX + inward * Skin * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(Skin, y1 - y0, z1 - z0), M.HallWall);
        }

        /// <summary>A thin slab against a wall that runs along x; inward is +1 for a south wall and -1 for a north wall.</summary>
        private static void XStrip(Transform root, string name, float faceZ, float x0, float x1, float y0, float y1, float inward = 1)
        {
            Flat(root, name, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, faceZ + inward * Skin * 0.5f),
                new Vector3(x1 - x0, y1 - y0, Skin), M.HallWall);
        }

        private static void Flat(Transform root, string name, Vector3 center, Vector3 size, Material material)
        {
            GameObject go = GreyboxKit.Box(name, root, center, size, material, false);
            go.layer = L.VisualOnlyLayer;
        }
    }
}
