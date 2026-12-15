using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Cinema.Editor
{
    public enum AssetKind { Model, Texture }

    /// <summary>Where a model's pivot must sit. Hinge: door leaf, pivot on the hinge edge at floor level.</summary>
    public enum PivotRule { BaseCenter, Hinge, None }

    /// <summary>One line of the asset table: a name the Blender session may deliver and what it must look like.</summary>
    public sealed class AssetSpec
    {
        public string Name;
        public string Folder;            // "Customer" or "Props", under Art/CinemaAssets
        public AssetKind Kind;
        public Vector3 Size;             // width (x), depth (z), height (y) in metres; zero for textures and unit-size models
        public PivotRule Pivot;
        public string Replaces;          // the prefab part this model replaces
        public int Order;                // delivery order from design section 11
        public bool Delivered;           // false: the name is reserved, nothing delivered yet
        public bool Humanoid;
        public string[] Clips;           // clips a humanoid model should carry; a missing one is a warning, Idle plays instead
        public string[] HandSlots;       // bones a humanoid model must carry; a missing one is an error
    }

    /// <summary>
    /// Brings finished models from the Blender folder into the project and checks them against the table.
    /// Batch: tools/unity.ps1 -Method Cinema.Editor.VisualImporter.ImportFromCommandLine -ExtraArgs -assetSource,"C:\path\cinema"
    /// Safe to run again: unchanged files are left alone and every .meta file (and GUID) stays.
    /// </summary>
    public static class VisualImporter
    {
        public const string Root = "Assets/_Project/Art/CinemaAssets";
        public const float ScaleTolerance = 0.25f;
        public const float PivotTolerance = 0.05f;

        public static readonly string[] CustomerClips = { "Idle", "Walk", "Sit", "SitIdle", "StandUp", "Eat", "Angry", "PhoneSit", "Sneak",
            "IdleCarry", "WalkCarry", "Take", "IdleImpatient", "WalkAngry", "LaughSit", "ClapSit", "ScaredSit", "AnnoyedSit" };
        public static readonly string[] CustomerBodies = { "Customer_Hoodie", "Customer_Ponytail", "Customer_Curly", "Customer_Cap", "Customer_Elder", "Customer_Bob" };
        public static readonly string[] CustomerShapes = { "Happy", "Angry", "Sad", "Surprised", "Bored", "Blink", "MouthOpen" };
        public static readonly string[] ArmsClips = { "Empty", "HoldFlashlight", "HoldMop", "MopUse", "HoldRepairKit", "Repair", "HoldBucket", "PourBucket", "GiveBucket", "Interact" };
        public static readonly string[] HandSlots = { "LeftHandSlot", "RightHandSlot" };

        /// <summary>The one table of known names. A later delivery needs a new line here, or nothing.</summary>
        public static readonly IReadOnlyList<AssetSpec> Table = BuildTable();

        private static List<AssetSpec> BuildTable()
        {
            var list = new List<AssetSpec>();
            void Model(string name, string folder, float w, float d, float h, PivotRule pivot, string replaces, int order, bool delivered, bool humanoid = false) =>
                list.Add(new AssetSpec { Name = name, Folder = folder, Kind = AssetKind.Model, Size = new Vector3(w, d, h), Pivot = pivot,
                    Replaces = replaces, Order = order, Delivered = delivered, Humanoid = humanoid,
                    Clips = humanoid ? CustomerClips : null, HandSlots = humanoid ? HandSlots : null });
            void Texture(string name, string folder, string replaces, int order) =>
                list.Add(new AssetSpec { Name = name, Folder = folder, Kind = AssetKind.Texture, Pivot = PivotRule.None,
                    Replaces = replaces, Order = order, Delivered = true });

            // All six bodies together in the T-pose they are bound in: the depth runs from the cap brim (.36) to the ponytail (.45).
            Model("Customer", "Customer", 1.60f, 0.81f, 1.74f, PivotRule.BaseCenter, "Customer/Visual", 1, true, true);
            foreach (char look in "ABCDEFGHIJ") Texture("Customer_" + look, "Customer", "customer look " + look, 1);
            Model("PlayerArms", "PlayerArms", 0, 0, 0, PivotRule.None, "Player/Eye/PlayerArms (Generic, HandAnchor)", 6, true);
            list[list.Count - 1].Clips = ArmsClips;
            list[list.Count - 1].HandSlots = new[] { "HandAnchor" };
            Model("CashDrawer", "Props", 0, 0, 0, PivotRule.None, "TicketDesk/Visual/CashDrawer (register origin)", 3, true);
            Model("Seat", "Props", 0.81f, 0.64f, 0.90f, PivotRule.BaseCenter, "Seat/Visual", 2, true);
            Model("TicketDesk", "Props", 3.30f, 0.90f, 1.05f, PivotRule.BaseCenter, "TicketDesk/Visual", 3, true);
            Model("CashRegister", "Props", 0.48f, 0.46f, 0.42f, PivotRule.BaseCenter, "TicketDesk/Visual/CashRegister", 3, true);
            Model("TicketPrinter", "Props", 0.34f, 0.32f, 0.25f, PivotRule.BaseCenter, "TicketDesk/Visual/TicketPrinter", 3, true);
            Model("Ticket", "Props", 0.10f, 0.01f, 0.17f, PivotRule.BaseCenter, "TicketDesk/Visual/Ticket", 3, true);
            Texture("CinemaProps", "Props", "shared texture of all props", 2);
            Model("PopcornMachine", "Props", 2.10f, 0.90f, 1.90f, PivotRule.BaseCenter, "PopcornMachine/Visual", 4, true);
            Model("Bucket", "Props", 0.30f, 0.30f, 0.28f, PivotRule.BaseCenter, "Bucket/Visual", 4, true);
            Model("PopcornFill", "Props", 0, 0, 0, PivotRule.None, "Bucket/Content (unit size, scaled by code)", 4, true);
            Model("BucketStack", "Props", 0.50f, 0.53f, 0.90f, PivotRule.BaseCenter, "BucketStack/Visual", 4, true);
            Model("PopcornSpill", "Props", 0.77f, 0.66f, 0.05f, PivotRule.BaseCenter, "Dirt/Visual", 4, true);
            // Still to come, design section 11 order. Sizes are those of the greybox shapes.
            Model("Projector", "Props", 0.88f, 0.73f, 1.63f, PivotRule.BaseCenter, "Projector/Visual", 5, true);
            Model("ProjectorReel", "Props", 0.064f, 0.37f, 0.37f, PivotRule.None, "Projector/ReelA and ReelB (new part, placed twice)", 5, true);
            Model("Mop", "Props", 0.30f, 1.22f, 0.09f, PivotRule.BaseCenter, "Mop/Visual", 6, true);
            Model("Flashlight", "Props", 0.09f, 0.31f, 0.09f, PivotRule.BaseCenter, "Flashlight/Visual", 6, true);
            Model("RepairKit", "Props", 0.35f, 0.16f, 0.25f, PivotRule.BaseCenter, "RepairKit/Visual", 6, true);
            Model("HallDoor", "Props", 1.19f, 0.18f, 2.18f, PivotRule.Hinge, "HallDoor/Visual", 7, true);
            Model("LightSwitch", "Props", 0.15f, 0.07f, 0.25f, PivotRule.BaseCenter, "LightSwitch/Visual", 7, true);
            Model("DoorFrame", "Props", 1.56f, .39f, 2.35f, PivotRule.BaseCenter, "Hall doorway (30,0,16)", 7, true);
            Model("LightSwitchToggle", "Props", .05f, .04f, .10f, PivotRule.None, "LightSwitch/Visual at (0,.10,.024)", 7, true);
            Model("ToolShelf", "Props", 5.20f, .60f, 1f, PivotRule.BaseCenter, "Depot shelf", 7, true);
            Model("QueueRope", "Props", .30f, 5f, 1f, PivotRule.BaseCenter, "Barrier rail lines", 7, true);
            Model("Bench", "Props", .49f, 1.98f, .45f, PivotRule.BaseCenter, "Foyer benches", 7, true);
            Model("Plant", "Props", .73f, .76f, 1.15f, PivotRule.BaseCenter, "Foyer plants", 7, true);
            Model("PosterFrame", "Props", 1.20f, .05f, 1.70f, PivotRule.None, "Poster frame (center pivot)", 7, true);
            Model("PosterArt", "Props", 1.10f, 0, 1.60f, PivotRule.None, "Poster art (own material)", 7, true);
            Model("HallSign", "Props", 1.40f, .11f, .50f, PivotRule.None, "Hall sign (center pivot)", 7, true);
            Model("EntranceSign", "Props", 4.26f, .86f, .97f, PivotRule.None, "Entrance sign", 7, true);
            foreach (string poster in new[] { "Space", "Love", "Monster", "Desert" }) Texture("Poster_" + poster, "Props", "poster " + poster, 7);
            Model("FilmScreen", "Props", 8.17f, 0.11f, 4.17f, PivotRule.None, "FilmScreen/Visual/Frame", 7, true);
            Model("FilmSurface", "Props", 8f, 0, 4f, PivotRule.None, "FilmScreen/Visual/Surface (own material)", 7, true);
            Model("HallPanel", "Props", 1.96f, 0.08f, 3.20f, PivotRule.None, "Hall side walls, sound panel (new, looks only)", 7, true);
            Model("HallWallLight", "Props", 0.10f, 0.07f, 0.60f, PivotRule.None, "Hall side walls, thin light (new, looks only)", 7, true);
            return list;
        }

        public static AssetSpec Find(string name) => Table.FirstOrDefault(s => s.Name == name);

        public static string ProjectPath(AssetSpec spec, string root = Root) =>
            $"{root}/{spec.Folder}/{spec.Name}{(spec.Kind == AssetKind.Model ? ".fbx" : ".png")}";

        // ---- import ----------------------------------------------------------------------------

        public static void ImportFromCommandLine()
        {
            string source = null;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-assetSource") source = args[i + 1];
            if (string.IsNullOrEmpty(source)) throw new ArgumentException("Pass -assetSource \"<folder>\"");
            List<string> report = ImportFolder(source);
            if (report.Any(l => l.StartsWith("failed")))
                throw new InvalidOperationException("Some assets failed, see the [Cinema] lines above.");
        }

        /// <summary>
        /// Copies every known FBX and PNG found under the folder into the project and checks each model, unchanged ones too.
        /// A model that fails validation never reaches the game: an update is rolled back to the previous file, a first delivery is removed.
        /// Returns the report lines it also logs: one per asset, starting with imported, unchanged, unknown or failed.
        /// The target root, table and import callback let tests use a scratch folder and simulate import exceptions.
        /// </summary>
        public static List<string> ImportFolder(string sourceFolder, string targetRoot = Root, IReadOnlyList<AssetSpec> table = null,
            Action<string> importAsset = null)
        {
            table = table ?? Table;
            var report = new List<string>();
            if (!Directory.Exists(sourceFolder))
            {
                report.Add($"failed: source folder not found: {sourceFolder}");
                Log(report);
                return report;
            }

            foreach (string file in Directory.GetFiles(sourceFolder, "*.*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                string name = Path.GetFileNameWithoutExtension(file);
                if (ext != ".fbx" && ext != ".png") continue;                       // .blend, README, scripts: not assets
                if (ext == ".png" && name.IndexOf("preview", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (file.Replace('\\', '/').Contains("/renders/")) continue;

                AssetSpec spec = table.FirstOrDefault(s => s.Name == name);
                AssetKind kind = ext == ".fbx" ? AssetKind.Model : AssetKind.Texture;
                if (spec == null || spec.Kind != kind)
                {
                    report.Add($"unknown: {name}{ext} is not in the asset table, not imported");
                    continue;
                }
                try
                {
                    report.Add(ImportOne(file, spec, targetRoot, importAsset));
                }
                catch (Exception e)
                {
                    report.Add($"failed: {name}: {e.Message}");
                }
            }
            AssetDatabase.SaveAssets();
            Log(report);
            return report;
        }

        private static string ImportOne(string file, AssetSpec spec, string targetRoot, Action<string> importAsset)
        {
            string target = ProjectPath(spec, targetRoot);
            bool existed = File.Exists(target);
            bool same = existed && SameContent(file, target);

            byte[] previous = existed && !same ? File.ReadAllBytes(target) : null;
            try
            {
                if (!same)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(file, target, true);                                 // overwrite in place keeps the .meta and GUID
                    if (importAsset != null) importAsset(target);
                    else AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
                }

                var warnings = new List<string>();
                if (spec.Kind == AssetKind.Model)
                {
                    List<string> problems = CheckImported(target, spec, warnings);
                    if (problems.Count > 0) throw new InvalidDataException(string.Join("; ", problems));
                }
                string warning = warnings.Count > 0 ? $" (warning: {string.Join("; ", warnings)})" : "";
                return same ? $"unchanged: {spec.Name}{warning}" : $"imported: {spec.Name}{(existed ? " (updated)" : "")}{warning}";
            }
            catch (Exception e)
            {
                if (same) return $"failed: {spec.Name}: {e.Message} (the game keeps the box until fixed)";
                if (previous != null)
                {
                    File.WriteAllBytes(target, previous);
                    AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
                    return $"failed: {spec.Name}: {e.Message} (previous version restored)";
                }
                AssetDatabase.DeleteAsset(target);
                // Import may have thrown before Unity registered the copied file.
                if (File.Exists(target)) File.Delete(target);
                return $"failed: {spec.Name}: {e.Message} (first delivery removed, the game keeps the box)";
            }
        }

        private static List<string> CheckImported(string path, AssetSpec spec, List<string> warnings)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) return new List<string> { "Unity could not load the model" };
            return Validate(model, spec, warnings);
        }

        private static void Log(List<string> report)
        {
            foreach (string line in report) Debug.Log("[Cinema] " + line);
        }

        private static bool SameContent(string a, string b)
        {
            if (new FileInfo(a).Length != new FileInfo(b).Length) return false;
            using (var sha = SHA256.Create())
            using (FileStream fa = File.OpenRead(a))
            using (FileStream fb = File.OpenRead(b))
                return sha.ComputeHash(fa).SequenceEqual(sha.ComputeHash(fb));
        }

        // ---- validation ------------------------------------------------------------------------

        /// <summary>Checks a model against the table. An empty list means the model can replace its box; warnings do not block.</summary>
        public static List<string> Validate(GameObject model, string assetName, List<string> warnings = null)
        {
            AssetSpec spec = Find(assetName);
            if (spec == null || spec.Kind != AssetKind.Model)
                return new List<string> { $"unknown asset name '{assetName}'" };
            return Validate(model, spec, warnings);
        }

        /// <summary>Errors block the model (scale, pivot, avatar, hand slots). A missing clip is only a warning: Idle plays instead.</summary>
        public static List<string> Validate(GameObject model, AssetSpec spec, List<string> warnings = null)
        {
            var problems = new List<string>();
            warnings = warnings ?? new List<string>();
            if (model == null)
            {
                problems.Add("model is missing");
                return problems;
            }

            bool persistent = EditorUtility.IsPersistent(model);
            GameObject probe = persistent ? Object.Instantiate(model) : model;
            try
            {
                if (!TryMeasure(probe, out Bounds bounds))
                {
                    problems.Add("model has no mesh");
                    return problems;
                }
                if (spec.Pivot != PivotRule.None || spec.Size != Vector3.zero) CheckScale(spec, bounds.size, problems);
                CheckPivot(spec, bounds, problems);
                if (spec.Humanoid) CheckHumanoid(model, probe, persistent, spec, problems, warnings);
                if (spec.Name == "Customer") CheckBodies(probe, problems);
                if (spec.Name == "PlayerArms") CheckArms(model, probe, persistent, spec, problems);
            }
            finally
            {
                if (persistent) Object.DestroyImmediate(probe);
            }
            return problems;
        }

        private static bool TryMeasure(GameObject probe, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            Matrix4x4 toRoot = probe.transform.worldToLocalMatrix;
            foreach (Renderer r in probe.GetComponentsInChildren<Renderer>())
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                Bounds b = r.bounds;
                // A skinned renderer's own bounds follow the animation range; the bind-pose mesh bounds are the rest size.
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                    b = TransformBounds(smr.sharedMesh.bounds, smr.transform.localToWorldMatrix);
                if (!any) { bounds = b; any = true; }
                else bounds.Encapsulate(b);
            }
            if (any)
            {
                // Express in the probe's own space so a placed probe measures like a loose one.
                Vector3 c = probe.transform.InverseTransformPoint(bounds.center);
                bounds = new Bounds(c, bounds.size);
            }
            return any;
        }

        private static Bounds TransformBounds(Bounds local, Matrix4x4 matrix)
        {
            Vector3 c = local.center, e = local.extents;
            var result = new Bounds(matrix.MultiplyPoint3x4(c), Vector3.zero);
            for (int i = 0; i < 8; i++)
                result.Encapsulate(matrix.MultiplyPoint3x4(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z)));
            return result;
        }

        private static void CheckScale(AssetSpec spec, Vector3 size, List<string> problems)
        {
            if (spec.Size == Vector3.zero) return;
            // Size is width (x), depth (z), height (y); Bounds.size is (x, y, z).
            void Axis(string axis, float actual, float expected)
            {
                if (expected <= 0) return;
                if (Mathf.Abs(actual - expected) > expected * ScaleTolerance)
                    problems.Add($"wrong scale: {axis} is {actual:0.###} m, expected {expected:0.###} m (more than {ScaleTolerance * 100:0}% off)");
            }
            Axis("width", size.x, spec.Size.x);
            Axis("depth", size.z, spec.Size.y);
            Axis("height", size.y, spec.Size.z);
        }

        private static void CheckPivot(AssetSpec spec, Bounds bounds, List<string> problems)
        {
            if (spec.Pivot == PivotRule.None) return;
            if (Mathf.Abs(bounds.min.y) > PivotTolerance)
                problems.Add($"pivot not at base: lowest point is {bounds.min.y:0.###} m from the pivot");
            float slackX = Mathf.Max(0.1f, bounds.size.x * 0.1f), slackZ = Mathf.Max(0.1f, bounds.size.z * 0.1f);
            if (spec.Pivot == PivotRule.BaseCenter)
            {
                if (Mathf.Abs(bounds.center.x) > slackX || Mathf.Abs(bounds.center.z) > slackZ)
                    problems.Add($"pivot not at base: centre is off by ({bounds.center.x:0.###}, {bounds.center.z:0.###}) m");
            }
            else if (Mathf.Abs(bounds.min.x) > PivotTolerance && Mathf.Abs(bounds.max.x) > PivotTolerance)
                problems.Add("pivot not on the hinge edge");
        }

        private static void CheckHumanoid(GameObject model, GameObject probe, bool persistent, AssetSpec spec, List<string> problems, List<string> warnings)
        {
            string path = persistent ? AssetDatabase.GetAssetPath(model) : "";
            if (path.Length == 0) { problems.Add("avatar cannot be checked: not an imported asset"); return; }
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            Avatar avatar = all.OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid) problems.Add("avatar is missing or not valid");
            else if (!avatar.isHuman) problems.Add("avatar is not humanoid");
            HashSet<string> clips = new HashSet<string>(all.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).Select(c => c.name));
            foreach (string clip in spec.Clips ?? CustomerClips)
                if (!clips.Contains(clip)) problems.Add($"clip '{clip}' is missing");
            foreach (string slot in spec.HandSlots ?? HandSlots)
                if (FindDeep(probe.transform, slot) == null) problems.Add($"hand slot '{slot}' is missing");
        }

        private static void CheckBodies(GameObject probe, List<string> problems)
        {
            var skins = probe.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skins.Length != CustomerBodies.Length) problems.Add($"Customer requires six skinned bodies; found {skins.Length}");
            foreach (string name in CustomerBodies)
            {
                var skin = skins.FirstOrDefault(s => s.name == name);
                if (skin == null) { problems.Add($"body '{name}' is missing"); continue; }
                foreach (string shape in CustomerShapes)
                    if (skin.sharedMesh == null || skin.sharedMesh.GetBlendShapeIndex(shape) < 0)
                        problems.Add($"body '{name}' blend shape '{shape}' is missing");
            }
        }

        private static void CheckArms(GameObject model, GameObject probe, bool persistent, AssetSpec spec, List<string> problems)
        {
            if (FindDeep(probe.transform, "HandAnchor") == null) problems.Add("PlayerArms bone 'HandAnchor' is missing");
            if (!persistent) { problems.Add("Generic avatar cannot be checked: not an imported asset"); return; }
            var all = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(model));
            var avatar = all.OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || avatar.isHuman) problems.Add("PlayerArms requires a valid Generic avatar");
            foreach (string clip in spec.Clips)
                if (!all.OfType<AnimationClip>().Any(c => c.name == clip)) problems.Add($"PlayerArms clip '{clip}' is missing");
        }

        public static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                Transform hit = FindDeep(child, name);
                if (hit != null) return hit;
            }
            return null;
        }
    }
}
