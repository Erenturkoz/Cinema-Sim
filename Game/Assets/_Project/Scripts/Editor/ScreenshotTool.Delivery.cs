using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cinema.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Cinema.Editor
{
    public static partial class ScreenshotTool
    {
        private static void CaptureUpgrades(Camera camera, SceneLayout layout)
        {
            float fov = camera.fieldOfView;
            var machine = Object.FindFirstObjectByType<PopcornMachine>().transform;
            var projector = Object.FindFirstObjectByType<Cinema.Game.Projector>().transform;
            var screen = Object.FindFirstObjectByType<FilmScreen>().GetComponent<Collider>().bounds.center;
            try
            {
                foreach (bool upgraded in new[] { false, true })
                {
                    foreach (var visual in layout.Upgrades) visual.Apply(upgraded);
                    string state = upgraded ? "after" : "before";
                    string hall = upgraded ? "e-hall-5rows" : "e-hall-4rows";
                    camera.fieldOfView = GreyboxLayout.SurveyFov;
                    Shoot(camera, hall, GreyboxLayout.HallSurveyEye, GreyboxLayout.HallSurveyTarget);
                    Seat front = (upgraded ? layout.FifthRowSeats : layout.ActiveSeats)[GreyboxLayout.Columns / 2];
                    Shoot(camera, hall + "-front", front.transform.position + Vector3.up * GreyboxLayout.SeatedEyeHeight, screen);
                    Shoot(camera, "e-entrance-" + state, GreyboxLayout.EntranceSurveyEye, GreyboxLayout.EntranceSurveyTarget);
                    Shoot(camera, "e-popcorn-" + state, machine.position + GreyboxLayout.MachineSurveyOffset,
                        machine.position + Vector3.up);
                    Shoot(camera, "e-projector-" + state, projector.position + GreyboxLayout.ProjectorSurveyOffset,
                        projector.position + Vector3.up);
                }
            }
            finally
            {
                foreach (var visual in layout.Upgrades) visual.Apply(false);
                camera.fieldOfView = fov;
            }
        }

        public static Vector2Int DeliveryResolution => new Vector2Int(1920, 1080);

        /// <summary>Use the real player's base camera with its depth-clearing arms overlay.</summary>
        public static Camera DeliveryPlayerCamera()
        {
            var player = Object.FindFirstObjectByType<PlayerController>();
            if (player == null || player.GetComponent<PlayerArms>() == null)
                throw new InvalidOperationException("Rebuild the scene with the delivered player arms before capturing.");
            Camera camera = player.GetComponentInChildren<Camera>();
            camera.fieldOfView = 75;
            camera.nearClipPlane = .05f;
            camera.aspect = (float)DeliveryResolution.x / DeliveryResolution.y;
            camera.cullingMask &= ~(1 << GameLayers.PlayerArmsIndex);
            var rig = player.GetComponent<PlayerArmsCamera>();
            if (rig == null || rig.ArmsCamera == null) throw new InvalidOperationException("Rebuild the player camera stack first.");
            rig.Synchronize();
            return camera;
        }

        /// <summary>
        /// Batch: tools/unity.ps1 -Method Cinema.Editor.ScreenshotTool.CaptureDelivery -Graphics.
        /// Poses delivered clips in the real generated scene. Arms use the actual player's camera, rig, bone,
        /// serialized tool grips and production renderer; the survey camera continues to hide the arms layer.
        /// No prefab or scene is saved by this method.
        /// </summary>
        public static void CaptureDelivery()
        {
            EditorSceneManager.OpenScene(GreyboxProject.ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(Folder);
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/_Project/Settings/CinemaRenderer.asset");
            if (renderer.rendererFeatures.Any(f => f != null && f.name == "PlayerArms"))
                throw new InvalidOperationException("Legacy Always-depth arms pass is still present; run GreyboxBuilder.Build.");
            DeliveryPlayerCamera();

            var spawned = new List<GameObject>();
            try
            {
                var survey = new GameObject("DeliverySurveyCamera");
                spawned.Add(survey);
                Camera camera = survey.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.03f, .03f, .04f);
                camera.fieldOfView = 75;
                camera.nearClipPlane = .05f;
                camera.farClipPlane = 120;
                camera.cullingMask &= ~(1 << GameLayers.PlayerArmsIndex);
                Shoot(camera, "c2-warmup", new Vector3(25, 1.6f, 11), new Vector3(27, 1.7f, 16));
                Shoot(camera, "c2-foyer-hall-door", new Vector3(25, 1.6f, 11), new Vector3(27, 1.7f, 16));
                Shoot(camera, "c2-entrance-outside", new Vector3(13, 1.6f, -6), new Vector3(13, 2.5f, 0));
                CaptureUpgrades(camera, Object.FindFirstObjectByType<SceneLayout>());
                Shoot(camera, "c2-tool-shelf", new Vector3(3.5f, 1.6f, 20.2f), new Vector3(3.5f, .65f, 23.55f));
                var lights = Object.FindFirstObjectByType<LightSwitch>();
                Vector3 switchFace = lights.transform.position + Vector3.up * .1f;
                Vector3 switchEye = switchFace + lights.transform.forward * .5f + lights.transform.right * .3f + Vector3.up * .06f;
                Shoot(camera, "c2-switch-on", switchEye, switchFace);
                // There is no game loop in this editor method; use the very same config angle as LightSwitch.SetOn.
                lights.Toggle.localRotation = Quaternion.Euler(new Cinema.Core.GameConfig().LightSwitchOffDegrees, 0, 0);
                Shoot(camera, "c2-switch-off", switchEye, switchFace);
                lights.Toggle.localRotation = Quaternion.identity;

                var layout = Object.FindFirstObjectByType<SceneLayout>();
                for (int i = 0; i < VisualImporter.CustomerBodies.Length; i++)
                {
                    var person = Object.Instantiate(layout.CustomerPrefab, new Vector3(21 + i * 1.2f, 0, 12), Quaternion.Euler(0, 180, 0));
                    spawned.Add(person);
                    var look = person.GetComponent<CustomerVisual>();
                    look.SelectBody(i);
                    look.SetLook(look.ActiveBody.name == "Customer_Elder" ? 4 : i);
                    Sample(look.Animator, "Idle", .3f);
                }
                Shoot(camera, "c2-six-customer-bodies", new Vector3(24, 1.5f, 6), new Vector3(24, .9f, 12));
                Clear(spawned);
                CaptureTicketDesk(spawned);
                CaptureStaff(spawned);
                CaptureDeliveryArms(spawned);
                CaptureGrowthScreens();
            }
            finally
            {
                Clear(spawned);
                File.Delete(Path.Combine(Folder, "c2-warmup.png"));
                File.Delete(Path.Combine(Folder, "c2-arms-warmup.png"));
                // Discard all temporary poses and moved tools; never save the shot setup into the game scene.
                EditorSceneManager.OpenScene(GreyboxProject.ScenePath, OpenSceneMode.Single);
            }
            Debug.Log("[Cinema] Delivery screenshots written to " + Folder);
        }

        private static void CaptureStaff(List<GameObject> spawned)
        {
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            var desk = Object.FindFirstObjectByType<TicketDesk>().transform;
            var camera = DeliveryPlayerCamera();
            var arms = camera.GetComponentInParent<PlayerArms>();
            arms.HiddenForTicket = true;
            try
            {
                var clerk = Object.Instantiate(layout.ClerkPrefab, layout.ClerkStand.position, layout.ClerkStand.rotation);
                spawned.Add(clerk.gameObject);
                Sample(clerk.GetComponentInChildren<Animator>(), "IdleCarry", .3f);
                var front = layout.TicketQueue[0].position;
                Shoot(camera, "f-clerk", front + Vector3.up * 1.6f, clerk.transform.position + Vector3.up * 1.35f);
                var customer = Object.Instantiate(layout.CustomerPrefab, front, Quaternion.identity);
                spawned.Add(customer);
                var look = customer.GetComponent<CustomerVisual>();
                look.SelectBody(0);
                look.SetLook(2);
                Sample(look.Animator, "Idle", .3f);
                Shoot(camera, "f-clerk-player", desk.TransformPoint(TicketPanel.EyeOffset),
                    desk.TransformPoint(TicketPanel.LookOffset));

                Vector3 spot = layout.ActiveSeats[GreyboxLayout.Columns - 1].StandPoint.position;
                var cleaner = Object.Instantiate(layout.CleanerPrefab, spot + Vector3.right * .76f, Quaternion.Euler(0, -90, 0));
                spawned.Add(cleaner.gameObject);
                cleaner.transform.Find("Visual/StaffMop").gameObject.SetActive(true);
                Sample(cleaner.GetComponentInChildren<Animator>(), "IdleCarry", .3f);
                var session = Object.FindFirstObjectByType<FilmSession>();
                spawned.Add(Object.Instantiate(session.DirtPrefab, spot + Vector3.up * .02f, Quaternion.identity));
                Shoot(camera, "f-cleaner", spot + new Vector3(-1.25f, 1.65f, 1.75f),
                    spot + new Vector3(.45f, .8f, 0));
            }
            finally { arms.HiddenForTicket = false; Clear(spawned); }
        }

        private static void CaptureTicketDesk(List<GameObject> spawned)
        {
            var desk = Object.FindFirstObjectByType<TicketDesk>();
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            Camera camera = DeliveryPlayerCamera();
            var arms = camera.GetComponentInParent<PlayerArms>();
            arms.HiddenForTicket = true;
            Vector3 eye = desk.transform.TransformPoint(TicketPanel.EyeOffset);
            Vector3 target = desk.transform.TransformPoint(TicketPanel.LookOffset);
            var customer = Object.Instantiate(layout.CustomerPrefab, layout.TicketQueue[0].position,
                Quaternion.LookRotation(layout.BoxOfficeStand.position - layout.TicketQueue[0].position));
            spawned.Add(customer);
            var look = customer.GetComponent<CustomerVisual>(); look.SelectBody(0); look.SetLook(2); Sample(look.Animator, "Idle", .3f);
            foreach (Transform child in customer.GetComponentsInChildren<Transform>(true))
                if (child.name == "Icons") child.gameObject.SetActive(false);
            var sold = new HashSet<Seat>(layout.ActiveSeats.Take(5));
            desk.GetComponentInChildren<TicketMonitor>().PreparePlan(layout.ActiveSeats, sold.Contains);
            Seat selected = layout.ActiveSeats.First(s => s.Row == 3 && s.Column == 3);
            var settings = GreyboxUi.CreatePanelSettings();
            string language = Loc.Language;
            try
            {
                foreach (string lang in new[] { "tr", "en" })
                {
                    Loc.SetLanguage(lang);
                    foreach (var shot in new[] { ("", 1920, 1080), ("-720p", 1280, 720), ("-ultrawide", 2560, 1080) })
                    ShootUi(camera, settings, "b-ticket-screen-" + lang + shot.Item1, eye, target, "Ticket.uxml", root =>
                    {
                        // Same UXML, view and chair layout as runtime. Add the production HUD to retain the clock card.
                        var hudRoot = new UnityEngine.UIElements.VisualElement();
                        hudRoot.style.position = Position.Absolute; hudRoot.style.left = 0; hudRoot.style.right = 0;
                        hudRoot.style.top = 0; hudRoot.style.bottom = 0;
                        AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(GreyboxUi.Folder + "/Hud.uxml").CloneTree(hudRoot);
                        root.Insert(0, hudRoot);
                        new HudView(hudRoot).Apply(new HudState { Visible = true, Day = 1, Session = 0, Sessions = 3,
                            ClockKey = "hud.clock.box", ClockSeconds = 63, Money = 50, HeldKey = "hud.held.None", BucketPercent = -1, CursorFree = true });
                        root.Q("ticket-panel").RemoveFromClassList("hidden");
                        new TicketPanelView(root, layout.ActiveSeats, (_, __) => { }, () => { }).Apply(sold.Contains, selected, 5, 3, 10,
                            Loc.T("ticket.choose"), false);
                        var bubble = root.Q<UnityEngine.UIElements.Label>("seat-bubble");
                        bubble.RemoveFromClassList("hidden"); bubble.text = Loc.T("ticket.request.1", selected.Name);
                        Vector3 point = camera.WorldToViewportPoint(customer.transform.position + Vector3.up * new Cinema.Core.GameConfig().TicketBubbleHeight);
                        bubble.style.left = UnityEngine.UIElements.Length.Percent(point.x * 100 - 8);
                        bubble.style.top = UnityEngine.UIElements.Length.Percent((1 - point.y) * 100 - 5);
                    }, shot.Item2, shot.Item3);
                }
                Shoot(camera, "b-desk-monitor", desk.transform.TransformPoint(new Vector3(-1.3f, 1.8f, 1.6f)),
                    desk.transform.TransformPoint(new Vector3(0, 1.2f, 0)), width: DeliveryResolution.x, height: DeliveryResolution.y);
            }
            finally { Loc.SetLanguage(language); arms.HiddenForTicket = false; Clear(spawned); }
        }
        private static void Sample(Animator animator, string clip, float normalized)
        {
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Play(clip, 0, normalized);
            animator.Update(0);
        }

        /// <summary>A CPU-skinned snapshot makes successive poses in one editor frame independent of GPU skinning caches.</summary>
        public static IDisposable BakeArmsForCapture(Animator animator) => new BakedArmsPose(animator);

        private sealed class BakedArmsPose : IDisposable
        {
            private readonly List<(SkinnedMeshRenderer skin, bool enabled, GameObject copy, Mesh mesh)> snapshots =
                new List<(SkinnedMeshRenderer, bool, GameObject, Mesh)>();

            public BakedArmsPose(Animator animator)
            {
                try
                {
                    foreach (var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        if (!skin.gameObject.activeInHierarchy) continue;
                        skin.forceMatrixRecalculationPerRender = true;
                        var mesh = new Mesh { name = "BakedArmsPose" };
                        var copy = new GameObject("BakedArmsPose");
                        snapshots.Add((skin, skin.enabled, copy, mesh));
                        skin.BakeMesh(mesh);
                        copy.transform.SetParent(skin.transform, false);
                        copy.layer = GameLayers.PlayerArmsIndex;
                        copy.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var renderer = copy.AddComponent<MeshRenderer>();
                        renderer.sharedMaterials = skin.sharedMaterials;
                        renderer.shadowCastingMode = skin.shadowCastingMode;
                        renderer.receiveShadows = skin.receiveShadows;
                        renderer.renderingLayerMask = skin.renderingLayerMask;
                        renderer.lightProbeUsage = skin.lightProbeUsage;
                        renderer.reflectionProbeUsage = skin.reflectionProbeUsage;
                        skin.enabled = false;
                    }
                }
                catch { Dispose(); throw; }
            }

            public void Dispose()
            {
                foreach (var snapshot in snapshots)
                {
                    if (snapshot.skin != null) snapshot.skin.enabled = snapshot.enabled;
                    Object.DestroyImmediate(snapshot.copy);
                    Object.DestroyImmediate(snapshot.mesh);
                }
                snapshots.Clear();
            }
        }

        private static void CaptureDeliveryArms(List<GameObject> spawned)
        {
            Camera camera = DeliveryPlayerCamera();
            PlayerArms arms = camera.GetComponentInParent<PlayerArms>();
            var handData = new SerializedObject(arms.GetComponent<Hand>());
            Transform anchor = (Transform)handData.FindProperty("anchor").objectReferenceValue;
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            var tools = Object.FindObjectsByType<HeldTool>(FindObjectsSortMode.None);
            bool warmed = false;

            // No alternate camera or alternate render pipeline: these images show exactly the player's render passes.
            void Pose(string clip, ToolType type, Vector3 feet, Vector3 target, string suffix = "")
            {
                Vector3 eye = feet + Vector3.up * new Cinema.Core.GameConfig().EyeHeight;
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                Sample(arms.Animator, clip, .35f);
                GameObject held = null;
                GameObject source = null;
                try
                {
                    if (type != ToolType.None)
                    {
                        source = type == ToolType.Bucket
                            ? AssetDatabase.LoadAssetAtPath<GameObject>(GreyboxPrefabs.Folder + "/Bucket.prefab")
                            : tools.Single(t => t.Type == type).gameObject;
                        var grip = new SerializedObject(source.GetComponent<HeldTool>());
                        // Only visuals are needed for a posed editor frame. Grips come from the real tool prefab.
                        held = new GameObject("DeliveryHeldVisual");
                        spawned.Add(held);
                        held.transform.SetParent(anchor, false);
                        held.transform.localPosition = grip.FindProperty("heldLocalPosition").vector3Value;
                        held.transform.localRotation = Quaternion.Euler(grip.FindProperty("heldLocalEuler").vector3Value);
                        Object.Instantiate(source.transform.Find("Visual").gameObject, held.transform, false);
                        GreyboxKit.SetLayerRecursive(held, GameLayers.PlayerArmsIndex);
                        if (type != ToolType.Bucket) source.SetActive(false);
                        if (clip == "Repair") held.SetActive(false);
                        if (type == ToolType.Flashlight)
                        {
                            var beam = Object.Instantiate(source.transform.Find("Beam").gameObject, held.transform, false).GetComponent<Light>();
                            var config = new Cinema.Core.GameConfig();
                            beam.enabled = true;
                            beam.range = config.FlashlightMeters;
                            beam.spotAngle = 2 * config.FlashlightHalfAngle;
                            beam.transform.rotation = Quaternion.LookRotation(target - (feet + Vector3.up * config.EyeHeight));
                            beam.gameObject.layer = 0;
                            Physics.SyncTransforms();
                            HeldTool.RefreshBeamLighting(beam, config);
                        }
                        if (type == ToolType.Bucket)
                        {
                            var content = VisualImporter.FindDeep(held.transform, "Content");
                            content.gameObject.SetActive(true);
                            float fill = clip == "PourBucket" ? .5f : 1;
                            content.localScale = new Vector3(.236f, .22f * fill, .236f);
                            content.localPosition = Vector3.up * (.02f + .11f * fill);
                        }
                    }
                    foreach (var r in arms.Animator.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
                    using (BakeArmsForCapture(arms.Animator))
                    {
                        if (!warmed)
                        {
                            Shoot(camera, "c2-arms-warmup", eye, target, width: DeliveryResolution.x, height: DeliveryResolution.y);
                            warmed = true;
                        }
                        Shoot(camera, "c2-arms-" + clip + suffix, eye, target, width: DeliveryResolution.x, height: DeliveryResolution.y);
                    }
                }
                finally
                {
                    if (held != null) { spawned.Remove(held); Object.DestroyImmediate(held); }
                    if (source != null && type != ToolType.Bucket) source.SetActive(true);
                }
            }

            Vector3 depotFeet = new Vector3(3.5f, 0, 21.7f);
            Vector3 depotTarget = new Vector3(3.5f, 1.2f, 23.55f);
            Pose("HoldFlashlight", ToolType.Flashlight, depotFeet, depotTarget);
            Pose("HoldMop", ToolType.Mop, depotFeet, depotTarget);
            Pose("HoldRepairKit", ToolType.RepairKit, depotFeet, depotTarget);
            Vector3 popFeet = layout.PopcornStand.position;
            Vector3 machineTarget = new Vector3(popFeet.x + .145f, 1.3f, 9);
            Pose("HoldBucket", ToolType.Bucket, popFeet, machineTarget);
            Pose("PourBucket", ToolType.Bucket, popFeet, machineTarget);
            // Staff eye close to the physical counter edge, to expose any hand/item clipping.
            Pose("HoldBucket", ToolType.Bucket, new Vector3(popFeet.x, 0, 9.76f), machineTarget, "-counter-close");
            var spill = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GreyboxPrefabs.Folder + "/Dirt.prefab"));
            spawned.Add(spill);
            spill.transform.position = new Vector3(25, .02f, 13);
            Pose("MopUse", ToolType.Mop, new Vector3(25, 0, 11.9f), spill.transform.position);
            var projector = Object.FindFirstObjectByType<Cinema.Game.Projector>();
            Pose("Repair", ToolType.RepairKit, new Vector3(13.6f, 0, 22), projector.transform.position + Vector3.up * 1.2f);
        }
    }
}
