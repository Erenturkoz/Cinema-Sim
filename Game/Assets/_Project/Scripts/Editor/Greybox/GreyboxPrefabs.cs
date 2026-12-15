using System.IO;
using Cinema.Game;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cinema.Editor
{
    /// <summary>Every prefab is a root (behaviour, collider) plus a child named Visual (looks only).</summary>
    internal class GreyboxPrefabs
    {
        public const string Folder = "Assets/_Project/Prefabs";

        public GameObject TicketDesk, PopcornMachine, BucketStack, HallDoor, Projector, LightSwitch, FilmScreen, Seat;
        public GameObject Flashlight, Mop, Bucket, RepairKit, Player, Customer;
        public GameObject Dirt;
        // Game objects, not components: a component reference to a fresh prefab is lost when the new scene opens.
        public GameObject Clerk, Cleaner;

        /// <summary>Phone in RightHandSlot space, tuned so it is held at the ear during PhoneSit with the screen turned out to the aisle.</summary>
        public static readonly Vector3 PhoneHandPosition = new Vector3(0f, 0f, 0f);
        public static readonly Vector3 PhoneHandEuler = new Vector3(62.13f, 147.66f, 235.68f);

        public static GreyboxPrefabs CreateAll()
        {
            Directory.CreateDirectory(Folder);
            var set = new GreyboxPrefabs();
            set.TicketDesk = set.MakeTicketDesk();
            set.PopcornMachine = set.MakePopcornMachine();
            set.Bucket = set.MakeBucket();
            set.BucketStack = set.MakeBucketStack();
            set.HallDoor = set.MakeHallDoor();
            set.Projector = set.MakeProjector();
            set.LightSwitch = set.MakeLightSwitch();
            set.FilmScreen = set.MakeFilmScreen();
            set.Seat = set.MakeSeat();
            set.Flashlight = set.MakeFlashlight();
            set.Mop = set.MakeMop();
            set.Dirt = set.MakeDirt();
            set.RepairKit = set.MakeRepairKit();
            set.Player = set.MakePlayer();
            set.Customer = set.MakeCustomer();
            set.Clerk = set.MakeStaff<Clerk>(GreyboxMaterials.ClerkUniform, "Customer_Cap");
            set.Cleaner = set.MakeStaff<Cleaner>(GreyboxMaterials.CleanerUniform, "Customer_Hoodie");
            return set;
        }

        private static GameObject Root(string name, Vector3 colliderCenter, Vector3 colliderSize, out Transform visual)
        {
            var root = new GameObject(name);
            visual = GreyboxKit.Empty("Visual", root.transform, Vector3.zero).transform;
            var box = root.AddComponent<BoxCollider>();
            box.center = colliderCenter;
            box.size = colliderSize;
            return root;
        }

        /// <summary>Puts the model of this name under the Visual with the shared props material. False (nothing changes) when there is no usable model.</summary>
        private static bool Model(Transform visual, string assetName, Vector3 localPosition = default)
        {
            Material props = CinemaModelAssets.Props();
            return props != null && GreyboxModels.Place(visual, assetName, localPosition, props) != null;
        }

        // Duplicate only the body mesh. Interaction, colliders and spinning reels stay on the original rig.
        private static void Variant(Transform visual, Cinema.Core.Upgrade upgrade, Material material, string fallback)
        {
            var change = visual.parent.gameObject.AddComponent<UpgradeVisual>();
            change.upgrade = upgrade;
            var body = visual.Find(fallback) ?? visual.GetChild(0);
            change.before = body.gameObject;
            change.after = Object.Instantiate(change.before, visual, false);
            change.after.name = upgrade.ToString();
            foreach (var renderer in change.after.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = material;
            change.Apply(false);
        }

        private static GameObject Save(GameObject root)
        {
            string path = $"{Folder}/{root.name}.prefab";
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return asset;
        }

        private GameObject MakeTicketDesk()
        {
            GameObject root = Root("TicketDesk", new Vector3(0, 0.5f, 0), new Vector3(3.2f, 1f, 0.8f), out Transform v);
            var desk = root.AddComponent<Cinema.Game.TicketDesk>();
            Material props = CinemaModelAssets.Props();
            if (GreyboxModels.Exists("TicketDesk") && props != null)
            {
                // Placement from the delivery notes: +Z is the staff side, -Z the customer side.
                GreyboxModels.Place(v, "TicketDesk", Vector3.zero, props);
                GreyboxModels.Place(v, "CashRegister", new Vector3(0.62f, 1.05f, 0.05f), props);
                GameObject drawer = GreyboxModels.Place(v, "CashDrawer", new Vector3(.62f, 1.05f, .05f), props);
                if (drawer != null) drawer.AddComponent<CashDrawer>();
                GreyboxModels.Place(v, "TicketPrinter", new Vector3(-0.80f, 1.05f, 0.05f), props);
                GameObject ticket = GreyboxModels.Place(v, "Ticket", new Vector3(-0.80f, 1.10f, 0.142f), props);
                if (ticket != null)
                {
                    ticket.SetActive(false);
                    GreyboxKit.SetField(desk, "ticket", ticket.transform);
                }
            }
            else
            {
                GreyboxKit.Box("Counter", v, new Vector3(0, 0.5f, 0), new Vector3(3.2f, 1f, 0.8f), GreyboxMaterials.Desk, false);
                GreyboxKit.Box("Top", v, new Vector3(0, 1.02f, 0), new Vector3(3.3f, 0.06f, 0.9f), GreyboxMaterials.DeskTop, false);
                GreyboxKit.Box("TicketPrinter", v, new Vector3(-0.8f, 1.2f, 0.05f), new Vector3(0.4f, 0.3f, 0.3f), GreyboxMaterials.Switch, false);
            }
            // Low monitor between register (+.62) and printer (-.80); the customer's face remains above it.
            GreyboxKit.Box("MonitorBase", v, new Vector3(-.10f, 1.08f, .02f), new Vector3(.26f, .04f, .20f), GreyboxMaterials.Switch, false);
            GreyboxKit.Box("MonitorStem", v, new Vector3(-.10f, 1.14f, .02f), new Vector3(.06f, .10f, .05f), GreyboxMaterials.Switch, false);
            var monitor = GreyboxKit.Empty("TicketMonitor", v, new Vector3(-.10f, 1.27f, .02f));
            GreyboxKit.Box("MonitorFrame", monitor.transform, Vector3.zero, new Vector3(.52f, .32f, .06f), GreyboxMaterials.Projector, false);
            GreyboxKit.SetField(monitor.AddComponent<TicketMonitor>(), "lampMaterial", GreyboxMaterials.MonitorLamp);
            GreyboxKit.Box("MonitorScreen", monitor.transform, new Vector3(0, 0, .032f), new Vector3(.46f, .26f, .005f), GreyboxMaterials.Projector, false);
            GreyboxKit.Box("Keyboard", v, new Vector3(-.10f, 1.075f, .28f), new Vector3(.52f, .035f, .15f), GreyboxMaterials.Switch, false);
            for (int row = 0; row < 3; row++)
                for (int key = 0; key < 10; key++)
                    GreyboxKit.Box("Key", v, new Vector3(-.325f + key * .05f, 1.098f, .23f + row * .045f), new Vector3(.036f, .009f, .027f), GreyboxMaterials.Concrete, false);
            var monitorHit = root.AddComponent<BoxCollider>();
            monitorHit.center = new Vector3(-.10f, 1.27f, .02f); monitorHit.size = new Vector3(.52f, .32f, .07f);
            return Save(root);
        }

        private GameObject MakePopcornMachine()
        {
            // Counter-height collider across the whole width, cabinet collider only on the right so the serving spot stays clear.
            GameObject root = Root("PopcornMachine", new Vector3(0, 0.5f, 0), new Vector3(2f, 1f, 0.8f), out Transform v);
            var cabinet = root.AddComponent<BoxCollider>();
            cabinet.center = new Vector3(0.65f, 1.45f, 0);
            cabinet.size = new Vector3(0.6f, 0.9f, 0.7f);
            if (!Model(v, "PopcornMachine"))
            {
                GreyboxKit.Box("Counter", v, new Vector3(0, 0.5f, 0), new Vector3(2f, 1f, 0.8f), GreyboxMaterials.Desk, false);
                GreyboxKit.Box("Cabinet", v, new Vector3(0.65f, 1.3f, 0), new Vector3(0.6f, 0.6f, 0.7f), GreyboxMaterials.Machine, false);
                GreyboxKit.Box("Glass", v, new Vector3(0.65f, 1.75f, 0), new Vector3(0.55f, 0.3f, 0.65f), GreyboxMaterials.Glass, false);
            }
            Variant(v, Cinema.Core.Upgrade.FastPopcorn, GreyboxMaterials.Cobalt, "Cabinet");
            var machine = root.AddComponent<Cinema.Game.PopcornMachine>();
            var spill = GreyboxKit.Empty("SpillPoint", root.transform, new Vector3(1.3f, 0, .8f));
            GreyboxKit.SetField(machine, "spillPoint", spill.transform);
            return Save(root);
        }

        private GameObject MakeBucketStack()
        {
            GameObject root = Root("BucketStack", new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.9f, 0.5f), out Transform v);
            if (!Model(v, "BucketStack"))
            {
                GreyboxKit.Box("Stand", v, new Vector3(0, 0.3f, 0), new Vector3(0.5f, 0.6f, 0.5f), GreyboxMaterials.Desk, false);
                GreyboxKit.Cylinder("Buckets", v, new Vector3(0, 0.75f, 0), new Vector3(0.4f, 0.15f, 0.4f), GreyboxMaterials.StackWhite);
            }
            GreyboxKit.SetField(root.AddComponent<Cinema.Game.BucketStack>(), "bucketPrefab", Bucket);
            return Save(root);
        }

        private GameObject MakeHallDoor()
        {
            GameObject root = Root("HallDoor", new Vector3(0.6f, 1.1f, 0), new Vector3(1.2f, 2.2f, 0.1f), out Transform v);
            GreyboxKit.Box("Leaf", v, new Vector3(0.6f, 1.1f, 0), new Vector3(1.2f, 2.2f, 0.1f), GreyboxMaterials.Door, false);
            GreyboxKit.Box("Handle", v, new Vector3(1.05f, 1.05f, 0.08f), new Vector3(0.1f, 0.05f, 0.08f), GreyboxMaterials.Switch, false);
            if (GreyboxModels.Swap(v, "HallDoor", CinemaModelAssets.Props())) v.gameObject.AddComponent<HallDoorVisual>();
            root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            root.AddComponent<Cinema.Game.HallDoor>();
            return Save(root);
        }

        private GameObject MakeProjector()
        {
            GameObject root = Root("Projector", new Vector3(0, 0.65f, 0), new Vector3(0.9f, 1.3f, 0.6f), out Transform v);
            var projector = root.AddComponent<Cinema.Game.Projector>();
            if (Model(v, "Projector"))
            {
                // The two film reels sit on the body (positions from the delivery notes) and turn while a film runs.
                var reels = new System.Collections.Generic.List<Transform>();
                foreach (var spot in new[] { ("ReelA", new Vector3(0.375f, 1.60f, 0.20f)), ("ReelB", new Vector3(0.375f, 1.56f, -0.205f)) })
                    if (Model(v, "ProjectorReel", spot.Item2))
                    {
                        Transform reel = v.GetChild(v.childCount - 1);
                        reel.name = spot.Item1;
                        reels.Add(reel);
                    }
                GreyboxKit.SetObjectArray(projector, "reels", reels.ToArray());
            }
            else
            {
                GreyboxKit.Box("Pedestal", v, new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.9f, 0.5f), GreyboxMaterials.Concrete, false);
                GreyboxKit.Box("Body", v, new Vector3(0, 1.1f, 0), new Vector3(0.9f, 0.4f, 0.6f), GreyboxMaterials.Projector, false);
                GreyboxKit.Box("Lens", v, new Vector3(0, 1.1f, 0.35f), new Vector3(0.25f, 0.25f, 0.15f), GreyboxMaterials.Switch, false);
            }
            Variant(v, Cinema.Core.Upgrade.SturdyProjector, GreyboxMaterials.Copper, "Body");
            return Save(root);
        }

        private GameObject MakeLightSwitch()
        {
            GameObject root = Root("LightSwitch", new Vector3(0, 0.1f, 0), new Vector3(0.2f, 0.3f, 0.1f), out Transform v);
            GreyboxKit.Box("Plate", v, new Vector3(0, 0.1f, 0), new Vector3(0.15f, 0.25f, 0.04f), GreyboxMaterials.Switch, false);
            GreyboxKit.Box("Toggle", v, new Vector3(0, 0.12f, 0.03f), new Vector3(0.05f, 0.1f, 0.04f), GreyboxMaterials.Projector, false);
            var lights = root.AddComponent<Cinema.Game.LightSwitch>();
            if (GreyboxModels.Exists("LightSwitchToggle") && GreyboxModels.Swap(v, "LightSwitch", CinemaModelAssets.Props()))
            {
                var toggle = GreyboxModels.Place(v, "LightSwitchToggle", new Vector3(0, .10f, .024f), CinemaModelAssets.Props());
                GreyboxKit.SetField(lights, "toggle", toggle.transform);
                GreyboxFoyer.MarkStatic(v.GetChild(0).gameObject);
                GreyboxKit.SetLayerRecursive(v.gameObject, GreyboxLayout.VisualOnlyLayer);
            }
            return Save(root);
        }

        private GameObject MakeFilmScreen()
        {
            GameObject root = Root("FilmScreen", new Vector3(0, 2f, 0), new Vector3(8f, 4f, 0.1f), out Transform v);
            var screen = root.AddComponent<Cinema.Game.FilmScreen>();
            // The delivered surface shows a film upright and unmirrored by itself, so it gets no rotation here.
            GameObject surface = GreyboxModels.Place(v, "FilmSurface", Vector3.zero, GreyboxMaterials.Screen);
            if (surface != null) surface.name = "Surface";
            else
            {
                // Unity's Quad faces -Z with (0,1) at audience top-left; avoid the cube's reversed back-face UVs.
                surface = GameObject.CreatePrimitive(PrimitiveType.Quad);
                surface.name = "Surface";
                surface.transform.SetParent(v, false);
                surface.transform.localPosition = new Vector3(0, 2f, -.051f);
                surface.transform.localScale = new Vector3(8f, 4f, 1f);
                Object.DestroyImmediate(surface.GetComponent<Collider>());
                surface.GetComponent<Renderer>().sharedMaterial = GreyboxMaterials.Screen;
            }
            if (Model(v, "FilmScreen")) v.GetChild(v.childCount - 1).name = "Frame";
            else GreyboxKit.Box("Frame", v, new Vector3(0, 2f, 0.07f), new Vector3(8.3f, 4.3f, 0.04f), GreyboxMaterials.Projector, false);
            GreyboxKit.SetField(screen, "surface", surface.GetComponentInChildren<Renderer>());
            return Save(root);
        }

        private GameObject MakeSeat()
        {
            // The model seat is 0.81 x 0.64 x 0.90 with the cushion top at 0.35 m. Its SitPoint is on the floor, 0.30 m in front
            // of the hip spot, because the customer's root stays under the feet while sitting.
            Material props = CinemaModelAssets.Props();
            bool model = props != null && GreyboxModels.Exists("Seat");
            GameObject root = Root("Seat", new Vector3(0, 0.45f, 0), model ? new Vector3(0.8f, 0.9f, 0.64f) : new Vector3(0.6f, 0.9f, 0.6f), out Transform v);
            if (model) GreyboxModels.Place(v, "Seat", Vector3.zero, props);
            else
            {
                GreyboxKit.Box("Cushion", v, new Vector3(0, 0.4f, 0), new Vector3(0.6f, 0.15f, 0.55f), GreyboxMaterials.Seat, false);
                GreyboxKit.Box("Back", v, new Vector3(0, 0.7f, -0.25f), new Vector3(0.6f, 0.6f, 0.1f), GreyboxMaterials.SeatBack, false);
                GreyboxKit.Box("Base", v, new Vector3(0, 0.15f, 0), new Vector3(0.4f, 0.3f, 0.4f), GreyboxMaterials.Concrete, false);
            }
            Variant(v, Cinema.Core.Upgrade.ComfySeats, GreyboxMaterials.Velvet, "Back");
            Transform stand = GreyboxKit.Empty("StandPoint", root.transform, new Vector3(0, 0, GreyboxLayout.SeatLaneOffset - GreyboxLayout.SeatInset)).transform;
            Transform sit = GreyboxKit.Empty("SitPoint", root.transform, model ? new Vector3(0, 0, 0.30f) : new Vector3(0, 0.45f, 0)).transform;
            var seat = root.AddComponent<Seat>();
            GreyboxKit.SetField(seat, "StandPoint", stand);
            GreyboxKit.SetField(seat, "SitPoint", sit);
            var modifier = root.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1;
            return Save(root);
        }

        private GameObject MakeTool(string name, ToolType type, Vector3 colliderCenter, Vector3 colliderSize, out Transform visual)
        {
            GameObject root = Root(name, colliderCenter, colliderSize, out visual);
            var tool = root.AddComponent<HeldTool>();
            GreyboxKit.SetEnum(tool, "type", (int)type);
            return root;
        }

        private GameObject FinishTool(GameObject root)
        {
            var tool = root.GetComponent<HeldTool>();
            Vector3 position = tool.Type == ToolType.Flashlight ? new Vector3(0, -.045f, -.05f) :
                tool.Type == ToolType.Mop ? new Vector3(-.10f, -.17f, .20f) :
                tool.Type == ToolType.RepairKit ? new Vector3(0, -.20f, .04f) : new Vector3(-.12f, -.15f, .02f);
            Vector3 euler = tool.Type == ToolType.Mop ? new Vector3(36, -8, 0) :
                tool.Type == ToolType.RepairKit ? new Vector3(0, 170, 0) : Vector3.zero;
            var data = new SerializedObject(tool);
            data.FindProperty("heldLocalPosition").vector3Value = position;
            data.FindProperty("heldLocalEuler").vector3Value = euler;
            data.ApplyModifiedPropertiesWithoutUndo();
            if (tool.Type != ToolType.Bucket) GreyboxModels.Swap(root.transform.Find("Visual"), root.name, CinemaModelAssets.Props());
            GreyboxKit.SetLayerRecursive(root, LayerMask.NameToLayer(GameLayers.Tool));
            return Save(root);
        }

        private GameObject MakeFlashlight()
        {
            GameObject root = MakeTool("Flashlight", ToolType.Flashlight, new Vector3(0, 0.05f, 0), new Vector3(0.1f, 0.1f, 0.3f), out Transform v);
            GreyboxKit.Box("Body", v, new Vector3(0, 0.04f, 0), new Vector3(0.06f, 0.06f, 0.24f), GreyboxMaterials.Flashlight, false);
            GreyboxKit.Box("Head", v, new Vector3(0, 0.04f, 0.13f), new Vector3(0.09f, 0.09f, 0.05f), GreyboxMaterials.Projector, false);
            var beam = GreyboxKit.Empty("Beam", root.transform, new Vector3(0, 0.045f, 0.16f));
            var light = beam.AddComponent<Light>();
            light.type = LightType.Spot;
            var config = new Cinema.Core.GameConfig();
            light.range = config.FlashlightMeters;
            light.spotAngle = 2 * config.FlashlightHalfAngle;
            light.innerSpotAngle = config.FlashlightInnerAngle;
            light.intensity = config.FlashlightIntensity;
            light.color = new Color(1f, 0.95f, 0.8f);
            light.shadows = LightShadows.Soft;
            light.enabled = false;
            return FinishTool(root);
        }

        private GameObject MakeMop()
        {
            GameObject root = MakeTool("Mop", ToolType.Mop, new Vector3(0, 0.06f, 0.05f), new Vector3(0.3f, 0.12f, 1.25f), out Transform v);
            GreyboxKit.Box("Handle", v, new Vector3(0, 0.04f, -0.1f), new Vector3(0.04f, 0.04f, 1.0f), GreyboxMaterials.Shelf, false);
            GreyboxKit.Box("Head", v, new Vector3(0, 0.04f, 0.5f), new Vector3(0.3f, 0.08f, 0.2f), GreyboxMaterials.Mop, false);
            return FinishTool(root);
        }

        private GameObject MakeBucket()
        {
            GameObject root = MakeTool("Bucket", ToolType.Bucket, new Vector3(0, 0.14f, 0), new Vector3(0.3f, 0.28f, 0.3f), out Transform v);
            Transform content;
            if (GreyboxModels.Exists("Bucket") && GreyboxModels.Exists("PopcornFill") && Model(v, "Bucket"))
            {
                // The fill is a unit-size model: Bucket.UpdateVisual scales its height with the fill amount, the bottom stays at 0.02 m.
                Model(v, "PopcornFill", new Vector3(0, .13f, 0));
                content = v.GetChild(v.childCount - 1);
                content.name = "Content";
                content.localScale = new Vector3(.236f, .22f, .236f);
            }
            else
            {
                GreyboxKit.Box("Base", v, new Vector3(0, .01f, 0), new Vector3(.3f, .02f, .3f), GreyboxMaterials.StackWhite, false);
                foreach (float side in new[] { -.14f, .14f })
                {
                    GreyboxKit.Box("Side", v, new Vector3(side, .14f, 0), new Vector3(.02f, .28f, .3f), GreyboxMaterials.Bucket, false);
                    GreyboxKit.Box("Side", v, new Vector3(0, .14f, side), new Vector3(.3f, .28f, .02f), GreyboxMaterials.StackWhite, false);
                }
                content = GreyboxKit.Box("Content", v, new Vector3(0, .13f, 0), new Vector3(.26f, .22f, .26f), GreyboxMaterials.Glass, false).transform;
            }
            GreyboxKit.SetField(root.AddComponent<Cinema.Game.Bucket>(), "content", content);
            return FinishTool(root);
        }

        private GameObject MakeDirt()
        {
            GameObject root = Root("Dirt", Vector3.zero, new Vector3(.9f, .04f, .8f), out Transform v);
            if (!Model(v, "PopcornSpill"))
            {
                GreyboxKit.Cylinder("PatchA", v, Vector3.zero, new Vector3(.8f, .01f, .6f), GreyboxMaterials.Dirt);
                GreyboxKit.Cylinder("PatchB", v, new Vector3(.2f, 0, .15f), new Vector3(.55f, .01f, .6f), GreyboxMaterials.Dirt);
                GreyboxKit.Cylinder("PatchC", v, new Vector3(-.24f, 0, .1f), new Vector3(.45f, .01f, .4f), GreyboxMaterials.Dirt);
            }
            root.AddComponent<Cinema.Game.Dirt>();
            root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            GreyboxKit.SetLayerRecursive(root, LayerMask.NameToLayer(GameLayers.Tool));
            return Save(root);
        }

        private GameObject MakeRepairKit()
        {
            GameObject root = MakeTool("RepairKit", ToolType.RepairKit, new Vector3(0, 0.1f, 0), new Vector3(0.35f, 0.2f, 0.15f), out Transform v);
            GreyboxKit.Box("Case", v, new Vector3(0, 0.1f, 0), new Vector3(0.35f, 0.2f, 0.15f), GreyboxMaterials.RepairKit, false);
            GreyboxKit.Box("Handle", v, new Vector3(0, 0.22f, 0), new Vector3(0.15f, 0.04f, 0.04f), GreyboxMaterials.Projector, false);
            return FinishTool(root);
        }

        private GameObject MakeStaff<T>(Material uniform, string bodyName) where T : StaffMember
        {
            var root = new GameObject(typeof(T).Name);
            var member = root.AddComponent<T>();
            var visual = GreyboxKit.Empty("Visual", root.transform, Vector3.zero).transform;
            var rig = Customer.GetComponentInChildren<Animator>(true);
            if (rig != null)
            {
                var model = GreyboxModels.Place(visual, GreyboxModels.Load("Customer"), Vector3.zero);
                var animator = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
                animator.runtimeAnimatorController = rig.runtimeAnimatorController;
                animator.applyRootMotion = false;
                foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    skin.sharedMaterial = uniform;
                    skin.gameObject.SetActive(skin.name == bodyName);
                }
                GreyboxKit.SetField(member, "animator", animator);
            }
            else GreyboxKit.Capsule("Body", visual, Vector3.up * .85f, new Vector3(.6f, .85f, .6f), uniform);

            if (member is Cleaner)
            {
                var agent = root.GetComponent<UnityEngine.AI.NavMeshAgent>();
                agent.radius = .2f;
                agent.height = 1.7f;
                agent.avoidancePriority = 99;
                var mop = GreyboxKit.Empty("StaffMop", visual, Vector3.zero);
                GreyboxKit.Box("Head", mop.transform, new Vector3(0, .04f, .76f),
                    new Vector3(.35f, .08f, .16f), GreyboxMaterials.Mop, false);
                GreyboxKit.Box("Handle", mop.transform, new Vector3(0, .62f, .53f),
                    new Vector3(.035f, 1.26f, .035f), GreyboxMaterials.Shelf, false)
                    .transform.localRotation = Quaternion.Euler(-22, 0, 0);
                mop.SetActive(false);
                GreyboxKit.SetField(member, "mop", mop.transform);
            }
            GreyboxKit.SetLayerRecursive(root, GreyboxLayout.VisualOnlyLayer);
            return Save(root);
        }

        private GameObject MakeCustomer()
        {
            var root = new GameObject("Customer");
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = 1.7f;
            capsule.radius = 0.3f;
            capsule.center = new Vector3(0, 0.85f, 0);
            var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1.7f;
            Transform visual = GreyboxKit.Empty("Visual", root.transform, Vector3.zero).transform;
            GameObject model = GreyboxModels.Load("Customer");
            Material[] looks = model != null ? CinemaModelAssets.CustomerLooks() : null;
            var controller = model != null ? CinemaModelAssets.Controller() : null;
            bool real = model != null && controller != null && looks.Length > 0 && looks[0] != null;
            if (!real) GreyboxKit.Capsule("Body", visual, new Vector3(0, 0.85f, 0), new Vector3(0.6f, 0.85f, 0.6f), GreyboxMaterials.Customer);
            root.AddComponent<CustomerMover>();
            var customer = root.AddComponent<Cinema.Game.Customer>();
            Transform icons = GreyboxKit.Empty("Icons", root.transform, Vector3.up * (real ? 1.95f : 2f)).transform;
            var ticket = GreyboxKit.Box("Ticket", icons, Vector3.zero, new Vector3(.36f, .19f, .04f), GreyboxMaterials.PosterYellow, false);
            var popcorn = GreyboxKit.Box("Popcorn", icons, Vector3.zero, new Vector3(.23f, .26f, .06f), GreyboxMaterials.Machine, false);
            var angry = GreyboxKit.Sphere("Angry", icons, Vector3.zero, new Vector3(.29f, .29f, .08f), GreyboxMaterials.SeatBack);
            ticket.SetActive(false);
            popcorn.SetActive(false);
            angry.SetActive(false);
            GreyboxKit.SetField(customer, "icons", icons);
            GreyboxKit.SetField(customer, "ticketIcon", ticket);
            GreyboxKit.SetField(customer, "popcornIcon", popcorn);
            GreyboxKit.SetField(customer, "angryIcon", angry);
            if (real) MakeRealCustomer(root, visual, icons, model, controller, looks);
            else MakePhone(root, visual, icons, null);
            GreyboxKit.SetLayerRecursive(root, LayerMask.NameToLayer(GameLayers.Customer));
            return Save(root);
        }

        private static void MakeRealCustomer(GameObject root, Transform visual, Transform icons, GameObject model,
            UnityEditor.Animations.AnimatorController controller, Material[] looks)
        {
            GameObject body = GreyboxModels.Place(visual, model, Vector3.zero);
            var animator = body.GetComponent<Animator>() ?? body.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;   // offscreen customers still advance their state, only bones are skipped
            var skins = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var skin = skins[0];
            foreach (var renderer in skins)
            {
                renderer.sharedMaterial = looks[0];
                renderer.updateWhenOffscreen = false;
                renderer.skinnedMotionVectors = false;
                renderer.quality = SkinQuality.Bone4;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.gameObject.SetActive(renderer == skin);
            }
            skin.sharedMaterial = looks[0];
            skin.updateWhenOffscreen = false;
            skin.skinnedMotionVectors = false;
            skin.quality = SkinQuality.Bone4;
            skin.shadowCastingMode = ShadowCastingMode.On;
            skin.receiveShadows = true;
            skin.lightProbeUsage = LightProbeUsage.Off;
            skin.reflectionProbeUsage = ReflectionProbeUsage.Off;

            Transform left = VisualImporter.FindDeep(body.transform, "LeftHandSlot");
            Transform right = VisualImporter.FindDeep(body.transform, "RightHandSlot");

            // The bucket customers carry: the shared prop material, full of popcorn.
            Transform bucket = GreyboxKit.Empty("PopcornBucket", left, Vector3.zero).transform;
            Material props = CinemaModelAssets.Props();
            GreyboxModels.Place(bucket, "Bucket", Vector3.zero, props);
            GameObject fill = GreyboxModels.Place(bucket, "PopcornFill", new Vector3(0, .02f + .22f * .5f, 0), props);
            if (fill != null) fill.transform.localScale = new Vector3(.236f, .22f, .236f);
            bucket.gameObject.SetActive(false);

            MakePhone(root, right, icons, right);

            var look = root.AddComponent<CustomerVisual>();
            GreyboxKit.SetField(look, "animator", animator);
            GreyboxKit.SetField(look, "visual", visual);
            GreyboxKit.SetField(look, "icons", icons);
            GreyboxKit.SetField(look, "bucket", bucket);
            GreyboxKit.SetField(look, "leftHand", left);
            GreyboxKit.SetField(look, "rightHand", right);
            GreyboxKit.SetField(look, "body", skin);
            GreyboxKit.SetObjectArray(look, "bodies", skins);
            GreyboxKit.SetObjectArray(look, "looks", looks);
            GameObject takenTicket = GreyboxModels.Place(right, "Ticket", Vector3.zero, props);
            if (takenTicket != null)
            {
                takenTicket.SetActive(false);
                GreyboxKit.SetField(look, "takenTicket", takenTicket.transform);
            }
        }

        /// <summary>The phone: boxes at the greybox spot, or a child of the right hand slot on the real customer.</summary>
        private static void MakePhone(GameObject root, Transform visual, Transform icons, Transform hand)
        {
            var phone = root.AddComponent<PhoneTalk>();
            Transform parent = hand != null ? hand : visual;
            var screen = GreyboxKit.Empty("Phone", parent, hand != null ? PhoneHandPosition : new Vector3(.31f, 1.35f, .13f));
            if (hand != null) screen.transform.localRotation = Quaternion.Euler(PhoneHandEuler);
            // On the model the phone is lit by its own glow, so it reads from the aisle in the dark.
            GreyboxKit.Box("Case", screen.transform, Vector3.zero, new Vector3(.04f, .21f, .12f), GreyboxMaterials.SignDark, false);
            GreyboxKit.Box("Screen", screen.transform, Vector3.right * .022f, new Vector3(.01f, .18f, .1f), GreyboxMaterials.SignGlow, false);
            var glow = GreyboxKit.Empty("Glow", screen.transform, new Vector3(.04f, 0, .09f)).AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(.45f, .8f, 1f);
            glow.shadows = LightShadows.None;
            var icon = GreyboxKit.Empty("Talking", icons, Vector3.zero);
            GreyboxKit.Sphere("Bubble", icon.transform, Vector3.zero, new Vector3(.42f, .28f, .05f), GreyboxMaterials.SignGlow);
            GreyboxKit.Box("Tail", icon.transform, new Vector3(-.09f, -.11f, 0), new Vector3(.065f, .1f, .02f), GreyboxMaterials.SignGlow, false);
            for (int i = -1; i <= 1; i++)
                GreyboxKit.Sphere("Dot", icon.transform, new Vector3(i * .09f, 0, -.03f), Vector3.one * .045f, GreyboxMaterials.SignDark);
            screen.SetActive(false);
            icon.SetActive(false);
            GreyboxKit.SetField(phone, "screen", screen);
            GreyboxKit.SetField(phone, "glow", glow);
            GreyboxKit.SetField(phone, "talkingIcon", icon);
        }

        private GameObject MakePlayer()
        {
            var root = new GameObject("Player");
            var body = root.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.3f;
            body.center = new Vector3(0, 0.9f, 0);
            body.stepOffset = 0.3f;
            body.slopeLimit = 45f;
            body.skinWidth = 0.03f;

            Transform visual = GreyboxKit.Empty("Visual", root.transform, Vector3.zero).transform;
            GameObject capsule = GreyboxKit.Cylinder("Body", visual, new Vector3(0, 0.9f, 0), new Vector3(0.6f, 0.9f, 0.6f), GreyboxMaterials.PlayerBody);
            capsule.GetComponent<MeshRenderer>().enabled = false;

            GameObject eye = GreyboxKit.Empty("Eye", root.transform, new Vector3(0, 1.6f, 0));
            eye.tag = "MainCamera";
            var camera = eye.AddComponent<Camera>();
            camera.fieldOfView = 75f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 120f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.03f, 0.04f);
            eye.AddComponent<AudioListener>();
            var overlay = GreyboxKit.Empty("ArmsCamera", eye.transform, Vector3.zero).AddComponent<Camera>();
            root.AddComponent<PlayerArmsCamera>().Configure(camera, overlay);
            var overlaySettings = new SerializedObject(overlay.GetUniversalAdditionalCameraData());
            overlaySettings.FindProperty("m_ClearDepth").boolValue = true;
            overlaySettings.ApplyModifiedPropertiesWithoutUndo();

            GameObject anchor = GreyboxKit.Empty("HandAnchor", eye.transform, new Vector3(0.3f, -0.3f, 0.6f));
            GameObject armsModel = GreyboxModels.Place(eye.transform, "PlayerArms", Vector3.zero, CinemaModelAssets.Props());
            Transform handBone = armsModel != null ? VisualImporter.FindDeep(armsModel.transform, "HandAnchor") : null;
            if (handBone != null)
            {
                Object.DestroyImmediate(anchor);
                anchor = handBone.gameObject;
                var animator = armsModel.GetComponent<Animator>() ?? armsModel.AddComponent<Animator>();
                animator.runtimeAnimatorController = CinemaModelAssets.Controller(VisualImporter.ArmsClips,
                    VisualImporter.Root + "/PlayerArms/PlayerArmsAnimator.controller", "PlayerArms");
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var skin in armsModel.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.shadowCastingMode = ShadowCastingMode.Off;
                    skin.receiveShadows = false;
                    skin.updateWhenOffscreen = true;
                    skin.forceMatrixRecalculationPerRender = true;
                }
                var arms = root.AddComponent<PlayerArms>();
                GreyboxKit.SetField(arms, "animator", animator);
                GreyboxKit.SetField(arms, "anchor", handBone);
            }

            var hand = root.AddComponent<Hand>();
            GreyboxKit.SetField(hand, "anchor", anchor.transform);
            GreyboxKit.SetField(hand, "eye", eye.transform);
            var interactor = eye.AddComponent<Interactor>();
            GreyboxKit.SetField(interactor, "view", camera);
            GreyboxKit.SetField(interactor, "hand", hand);
            var controller = root.AddComponent<PlayerController>();
            GreyboxKit.SetField(controller, "eye", eye.transform);
            GreyboxKit.SetField(controller, "hand", hand);

            GreyboxKit.SetLayerRecursive(root, LayerMask.NameToLayer(GameLayers.Player));
            if (armsModel != null) GreyboxKit.SetLayerRecursive(armsModel, 11);
            return Save(root);
        }
    }
}
