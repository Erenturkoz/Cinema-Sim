using System.IO;
using Cinema.Game;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cinema.Editor
{
    /// <summary>Every prefab is a root (behaviour, collider) plus a child named Visual (looks only).</summary>
    internal class GreyboxPrefabs
    {
        public const string Folder = "Assets/_Project/Prefabs";

        public GameObject TicketDesk, PopcornMachine, BucketStack, HallDoor, Projector, LightSwitch, FilmScreen, Seat;
        public GameObject Flashlight, Mop, Bucket, RepairKit, Player, Customer;
        public GameObject Dirt;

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
            GreyboxKit.Box("Counter", v, new Vector3(0, 0.5f, 0), new Vector3(3.2f, 1f, 0.8f), GreyboxMaterials.Desk, false);
            GreyboxKit.Box("Top", v, new Vector3(0, 1.02f, 0), new Vector3(3.3f, 0.06f, 0.9f), GreyboxMaterials.DeskTop, false);
            root.AddComponent<Cinema.Game.TicketDesk>();
            GreyboxKit.Box("TicketPrinter", v, new Vector3(-0.8f, 1.2f, 0.05f), new Vector3(0.4f, 0.3f, 0.3f), GreyboxMaterials.Switch, false);
            return Save(root);
        }

        private GameObject MakePopcornMachine()
        {
            // Counter-height collider across the whole width, cabinet collider only on the right so the serving spot stays clear.
            GameObject root = Root("PopcornMachine", new Vector3(0, 0.5f, 0), new Vector3(2f, 1f, 0.8f), out Transform v);
            var cabinet = root.AddComponent<BoxCollider>();
            cabinet.center = new Vector3(0.65f, 1.45f, 0);
            cabinet.size = new Vector3(0.6f, 0.9f, 0.7f);
            GreyboxKit.Box("Counter", v, new Vector3(0, 0.5f, 0), new Vector3(2f, 1f, 0.8f), GreyboxMaterials.Desk, false);
            GreyboxKit.Box("Cabinet", v, new Vector3(0.65f, 1.3f, 0), new Vector3(0.6f, 0.6f, 0.7f), GreyboxMaterials.Machine, false);
            GreyboxKit.Box("Glass", v, new Vector3(0.65f, 1.75f, 0), new Vector3(0.55f, 0.3f, 0.65f), GreyboxMaterials.Glass, false);
            var machine = root.AddComponent<Cinema.Game.PopcornMachine>();
            var spill = GreyboxKit.Empty("SpillPoint", root.transform, new Vector3(1.3f, 0, .8f));
            GreyboxKit.SetField(machine, "spillPoint", spill.transform);
            return Save(root);
        }

        private GameObject MakeBucketStack()
        {
            GameObject root = Root("BucketStack", new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.9f, 0.5f), out Transform v);
            GreyboxKit.Box("Stand", v, new Vector3(0, 0.3f, 0), new Vector3(0.5f, 0.6f, 0.5f), GreyboxMaterials.Desk, false);
            GreyboxKit.Cylinder("Buckets", v, new Vector3(0, 0.75f, 0), new Vector3(0.4f, 0.15f, 0.4f), GreyboxMaterials.StackWhite);
            GreyboxKit.SetField(root.AddComponent<Cinema.Game.BucketStack>(), "bucketPrefab", Bucket);
            return Save(root);
        }

        private GameObject MakeHallDoor()
        {
            GameObject root = Root("HallDoor", new Vector3(0.6f, 1.1f, 0), new Vector3(1.2f, 2.2f, 0.1f), out Transform v);
            GreyboxKit.Box("Leaf", v, new Vector3(0.6f, 1.1f, 0), new Vector3(1.2f, 2.2f, 0.1f), GreyboxMaterials.Door, false);
            GreyboxKit.Box("Handle", v, new Vector3(1.05f, 1.05f, 0.08f), new Vector3(0.1f, 0.05f, 0.08f), GreyboxMaterials.Switch, false);
            root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            root.AddComponent<Cinema.Game.HallDoor>();
            return Save(root);
        }

        private GameObject MakeProjector()
        {
            GameObject root = Root("Projector", new Vector3(0, 0.65f, 0), new Vector3(0.9f, 1.3f, 0.6f), out Transform v);
            GreyboxKit.Box("Pedestal", v, new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.9f, 0.5f), GreyboxMaterials.Concrete, false);
            GreyboxKit.Box("Body", v, new Vector3(0, 1.1f, 0), new Vector3(0.9f, 0.4f, 0.6f), GreyboxMaterials.Projector, false);
            GreyboxKit.Box("Lens", v, new Vector3(0, 1.1f, 0.35f), new Vector3(0.25f, 0.25f, 0.15f), GreyboxMaterials.Switch, false);
            root.AddComponent<Cinema.Game.Projector>();
            return Save(root);
        }

        private GameObject MakeLightSwitch()
        {
            GameObject root = Root("LightSwitch", new Vector3(0, 0.1f, 0), new Vector3(0.2f, 0.3f, 0.1f), out Transform v);
            GreyboxKit.Box("Plate", v, new Vector3(0, 0.1f, 0), new Vector3(0.15f, 0.25f, 0.04f), GreyboxMaterials.Switch, false);
            GreyboxKit.Box("Toggle", v, new Vector3(0, 0.12f, 0.03f), new Vector3(0.05f, 0.1f, 0.04f), GreyboxMaterials.Projector, false);
            root.AddComponent<Cinema.Game.LightSwitch>();
            return Save(root);
        }

        private GameObject MakeFilmScreen()
        {
            GameObject root = Root("FilmScreen", new Vector3(0, 2f, 0), new Vector3(8f, 4f, 0.1f), out Transform v);
            var surface = GreyboxKit.Box("Surface", v, new Vector3(0, 2f, 0), new Vector3(8f, 4f, 0.1f), GreyboxMaterials.Screen, false);
            GreyboxKit.SetField(root.AddComponent<Cinema.Game.FilmScreen>(), "surface", surface.GetComponent<Renderer>());
            GreyboxKit.Box("Frame", v, new Vector3(0, 2f, 0.07f), new Vector3(8.3f, 4.3f, 0.04f), GreyboxMaterials.Projector, false);
            return Save(root);
        }

        private GameObject MakeSeat()
        {
            GameObject root = Root("Seat", new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.9f, 0.6f), out Transform v);
            GreyboxKit.Box("Cushion", v, new Vector3(0, 0.4f, 0), new Vector3(0.6f, 0.15f, 0.55f), GreyboxMaterials.Seat, false);
            GreyboxKit.Box("Back", v, new Vector3(0, 0.7f, -0.25f), new Vector3(0.6f, 0.6f, 0.1f), GreyboxMaterials.SeatBack, false);
            GreyboxKit.Box("Base", v, new Vector3(0, 0.15f, 0), new Vector3(0.4f, 0.3f, 0.4f), GreyboxMaterials.Concrete, false);
            Transform stand = GreyboxKit.Empty("StandPoint", root.transform, new Vector3(0, 0, GreyboxLayout.SeatLaneOffset - 0.5f)).transform;
            Transform sit = GreyboxKit.Empty("SitPoint", root.transform, new Vector3(0, 0.45f, 0)).transform;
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
            GreyboxKit.SetLayerRecursive(root, LayerMask.NameToLayer(GameLayers.Tool));
            return Save(root);
        }

        private GameObject MakeFlashlight()
        {
            GameObject root = MakeTool("Flashlight", ToolType.Flashlight, new Vector3(0, 0.05f, 0), new Vector3(0.1f, 0.1f, 0.3f), out Transform v);
            GreyboxKit.Box("Body", v, new Vector3(0, 0.04f, 0), new Vector3(0.06f, 0.06f, 0.24f), GreyboxMaterials.Flashlight, false);
            GreyboxKit.Box("Head", v, new Vector3(0, 0.04f, 0.13f), new Vector3(0.09f, 0.09f, 0.05f), GreyboxMaterials.Projector, false);
            var beam = GreyboxKit.Empty("Beam", root.transform, new Vector3(0, 0.04f, 0.16f));
            var light = beam.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = 8f;
            light.spotAngle = 30f;
            light.innerSpotAngle = 20f;
            light.intensity = 25f;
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
            GreyboxKit.Box("Base", v, new Vector3(0, .01f, 0), new Vector3(.3f, .02f, .3f), GreyboxMaterials.StackWhite, false);
            foreach (float side in new[] { -.14f, .14f })
            {
                GreyboxKit.Box("Side", v, new Vector3(side, .14f, 0), new Vector3(.02f, .28f, .3f), GreyboxMaterials.Bucket, false);
                GreyboxKit.Box("Side", v, new Vector3(0, .14f, side), new Vector3(.3f, .28f, .02f), GreyboxMaterials.StackWhite, false);
            }
            var content = GreyboxKit.Box("Content", v, new Vector3(0, .13f, 0), new Vector3(.26f, .22f, .26f), GreyboxMaterials.Glass, false);
            GreyboxKit.SetField(root.AddComponent<Cinema.Game.Bucket>(), "content", content.transform);
            return FinishTool(root);
        }

        private GameObject MakeDirt()
        {
            GameObject root = Root("Dirt", Vector3.zero, new Vector3(.9f, .04f, .8f), out Transform v);
            GreyboxKit.Cylinder("PatchA", v, Vector3.zero, new Vector3(.8f, .01f, .6f), GreyboxMaterials.Dirt);
            GreyboxKit.Cylinder("PatchB", v, new Vector3(.2f, 0, .15f), new Vector3(.55f, .01f, .6f), GreyboxMaterials.Dirt);
            GreyboxKit.Cylinder("PatchC", v, new Vector3(-.24f, 0, .1f), new Vector3(.45f, .01f, .4f), GreyboxMaterials.Dirt);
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
            GreyboxKit.Capsule("Body", visual, new Vector3(0, 0.85f, 0), new Vector3(0.6f, 0.85f, 0.6f), GreyboxMaterials.Customer);
            root.AddComponent<CustomerMover>();
            var customer = root.AddComponent<Cinema.Game.Customer>();
            Transform icons = GreyboxKit.Empty("Icons", root.transform, Vector3.up * 2f).transform;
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
            MakePhone(root, visual, icons);
            GreyboxKit.SetLayerRecursive(root, LayerMask.NameToLayer(GameLayers.Customer));
            return Save(root);
        }

        private static void MakePhone(GameObject root, Transform visual, Transform icons)
        {
            var phone = root.AddComponent<PhoneTalk>();
            var screen = GreyboxKit.Empty("Phone", visual, new Vector3(.31f, 1.35f, .13f));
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

            GameObject anchor = GreyboxKit.Empty("HandAnchor", eye.transform, new Vector3(0.3f, -0.3f, 0.6f));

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
            return Save(root);
        }
    }
}
