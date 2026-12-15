using System.IO;
using UnityEditor;
using UnityEngine;

namespace Cinema.Editor
{
    /// <summary>One flat colour per kind of object, stored as assets.</summary>
    internal static class GreyboxMaterials
    {
        private const string Folder = "Assets/_Project/Materials";

        public static Material FoyerFloor, HallFloor, Concrete, Wall, Sidewalk, Shelf;
        public static Material Desk, DeskTop, Machine, Glass, Bucket, StackWhite;
        public static Material Door, Projector, Switch, Screen, Seat, SeatBack;
        public static Material Dirt, ClerkUniform, CleanerUniform;
        public static Material Velvet, Copper, Cobalt, UnlitSign;
        public static Material Flashlight, Mop, RepairKit, PlayerBody, Customer;
        public static Material HallWall, HallCeiling;
        public static Material Ceiling, Carpet, PosterRed, PosterBlue, PosterGreen, PosterYellow, Wood, Leaf, Pot, Barrier, SignDark, SignGlow, MonitorLamp;

        public static void CreateAll()
        {
            Directory.CreateDirectory(Folder);
            FoyerFloor = Make("FoyerFloor", new Color(0.55f, 0.43f, 0.32f));
            // Hall surfaces from the delivery notes: dark matt anthracite, the red belongs to the seats alone.
            HallFloor = Make("HallFloor", Hex(0x26, 0x27, 0x2D), null, 0.05f);
            HallWall = Make("HallWall", Hex(0x2E, 0x30, 0x37), null, 0.05f);
            HallCeiling = Make("HallCeiling", Hex(0x1A, 0x1B, 0x1F), null, 0.05f);
            Concrete = Make("Concrete", new Color(0.45f, 0.46f, 0.48f));
            Wall = Make("Wall", new Color(0.86f, 0.80f, 0.68f));
            Sidewalk = Make("Sidewalk", new Color(0.25f, 0.26f, 0.28f));
            Shelf = Make("Shelf", new Color(0.50f, 0.40f, 0.28f));
            Desk = Make("Desk", new Color(0.45f, 0.26f, 0.14f));
            DeskTop = Make("DeskTop", new Color(0.78f, 0.62f, 0.38f));
            Machine = Make("Machine", new Color(0.85f, 0.12f, 0.12f));
            Glass = Make("Glass", new Color(1.0f, 0.85f, 0.3f));
            Bucket = Make("Bucket", new Color(0.9f, 0.15f, 0.15f));
            StackWhite = Make("BucketStack", new Color(0.95f, 0.95f, 0.95f));
            Door = Make("Door", new Color(0.30f, 0.17f, 0.10f));
            Projector = Make("Projector", new Color(0.22f, 0.24f, 0.28f));
            Switch = Make("Switch", new Color(0.95f, 0.95f, 0.9f));
            Screen = Make("Screen", new Color(0.9f, 0.92f, 1f), new Color(0.35f, 0.38f, 0.5f));
            Dirt = Make("Dirt", new Color(.46f, .35f, .12f));
            Seat = Make("Seat", new Color(0.65f, 0.08f, 0.14f));
            SeatBack = Make("SeatBack", new Color(0.45f, 0.05f, 0.10f));
            Flashlight = Make("Flashlight", new Color(1f, 0.85f, 0.1f));
            Mop = Make("Mop", new Color(0.15f, 0.45f, 0.9f));
            RepairKit = Make("RepairKit", new Color(1f, 0.5f, 0.05f));
            PlayerBody = Make("PlayerBody", new Color(0.2f, 0.6f, 0.3f));
            Customer = Make("Customer", new Color(0.25f, 0.55f, 0.95f));
            Ceiling = Make("Ceiling", new Color(0.16f, 0.16f, 0.18f));
            Carpet = Make("Carpet", new Color(0.55f, 0.1f, 0.12f));
            PosterRed = Make("PosterRed", new Color(0.85f, 0.2f, 0.2f));
            PosterBlue = Make("PosterBlue", new Color(0.2f, 0.4f, 0.85f));
            PosterGreen = Make("PosterGreen", new Color(0.2f, 0.7f, 0.4f));
            PosterYellow = Make("PosterYellow", new Color(0.95f, 0.8f, 0.2f));
            Wood = Make("Wood", new Color(0.4f, 0.26f, 0.15f));
            Leaf = Make("Leaf", new Color(0.15f, 0.55f, 0.2f));
            Pot = Make("Pot", new Color(0.6f, 0.3f, 0.2f));
            Barrier = Make("Barrier", new Color(0.8f, 0.7f, 0.25f));
            SignDark = Make("SignDark", new Color(0.08f, 0.08f, 0.1f));
            SignGlow = Make("SignGlow", new Color(0.5f, 0.8f, 1f), new Color(0.25f, 0.5f, 0.8f));
            MonitorLamp = Make("MonitorLamp", Color.white, shader: "Universal Render Pipeline/Unlit");
            Velvet = TintedProps("Velvet", new Color(1.35f, .45f, .85f));
            // Customer B's teal clothing range excludes skin, hair and the neutral trousers.
            var looks = CinemaModelAssets.CustomerLooks();
            ClerkUniform = Repaint("ClerkUniform", looks[1], .44f, .53f, .35f, .96f, .84f);
            CleanerUniform = Repaint("CleanerUniform", looks[1], .44f, .53f, .35f, .57f, .87f);
            // Only the paint changes; popcorn, wood, metal and dials keep their own colours.
            Copper = RepaintedProps("Copper", .40f, .58f, .25f, .065f, .75f);
            Cobalt = RepaintedProps("Cobalt", .93f, 1.03f, .5f, .60f, .8f);
            UnlitSign = TintedProps("UnlitSign", new Color(.35f, .35f, .4f));
            AssetDatabase.SaveAssets();
        }

        private static Material TintedProps(string name, Color tint)
        {
            var material = Make(name, tint);
            var props = CinemaModelAssets.Props();
            if (props != null) material.SetTexture("_BaseMap", props.GetTexture("_BaseMap"));
            return material;
        }

        /// <summary>The shared palette with one hue range replaced. Hue runs past 1 so red can wrap.</summary>
        private static Material RepaintedProps(string name, float fromHue, float toHue, float minSaturation, float hue, float saturation)
            => Repaint(name, CinemaModelAssets.Props(), fromHue, toHue, minSaturation, hue, saturation);

        private static Material Repaint(string name, Material original, float fromHue, float toHue,
            float minSaturation, float hue, float saturation)
        {
            var material = Make(name, Color.white);
            var source = original != null ? original.GetTexture("_BaseMap") : null;
            if (source == null) return material;
            string sourcePath = AssetDatabase.GetAssetPath(source), path = $"{Folder}/T_{name}.png";
            if (!File.Exists(path)) AssetDatabase.CopyAsset(sourcePath, path); // keeps the import settings
            var palette = new Texture2D(2, 2);
            palette.LoadImage(File.ReadAllBytes(sourcePath));
            var pixels = palette.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color.RGBToHSV(pixels[i], out float h, out float s, out float v);
                bool paint = s >= minSaturation && (h >= fromHue && h <= toHue || h + 1 <= toHue);
                if (!paint) continue;
                var changed = Color.HSVToRGB(hue, saturation, v);
                changed.a = pixels[i].a;
                pixels[i] = changed;
            }
            palette.SetPixels(pixels);
            File.WriteAllBytes(path, palette.EncodeToPNG());
            Object.DestroyImmediate(palette);
            AssetDatabase.ImportAsset(path);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            return material;
        }

        private static Color Hex(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        private static Material Make(string name, Color color, Color? emission = null, float smoothness = 0.15f,
            string shader = "Universal Render Pipeline/Lit")
        {
            string path = $"{Folder}/M_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
