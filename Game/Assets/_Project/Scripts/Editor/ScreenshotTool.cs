using System;
using System.IO;
using System.Reflection;
using Cinema.Core;
using Cinema.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Cinema.Editor
{
    /// <summary>
    /// Renders fixed views of the greybox to Game/Logs/shots/.
    /// Batch: tools/unity.ps1 -Method Cinema.Editor.ScreenshotTool.Capture -Graphics
    /// </summary>
    public static partial class ScreenshotTool
    {
        private const int Width = 1280;
        private const int Height = 720;
        private static string Folder => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "shots");

        public static void Capture()
        {
            EditorSceneManager.OpenScene(GreyboxProject.ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(Folder);

            var holder = new GameObject("ScreenshotCamera");
            Camera camera = holder.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.03f, 0.04f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200f;
            camera.fieldOfView = 75f;
            camera.cullingMask &= ~(1 << GameLayers.PlayerArmsIndex);

            // The very first render of a batch run shows uninitialised materials, so render one throwaway frame.
            Shoot(camera, "warmup", new Vector3(13f, 1.6f, 0.6f), new Vector3(22f, 1.3f, 12f));
            Shoot(camera, "foyer", new Vector3(13f, 1.6f, 0.6f), new Vector3(22f, 1.3f, 12f));
            Shoot(camera, "ticket-desk", new Vector3(8.5f, 1.6f, 4.5f), new Vector3(5f, 1.0f, 9f));
            Shoot(camera, "hall-from-back", new Vector3(28.5f, 1.6f, 17.4f), new Vector3(24f, -0.5f, 33f));
            FlashlightShot(camera);

            camera.cullingMask &= ~(1 << GreyboxLayout.VisualOnlyLayer); // no ceilings from above
            camera.orthographic = true;
            camera.orthographicSize = 24f;
            Shoot(camera, "top-down", new Vector3(16f, 60f, 12f), new Vector3(16f, 0f, 12f), Vector3.forward);

            File.Delete(Path.Combine(Folder, "warmup.png"));
            Object.DestroyImmediate(holder);
            Debug.Log("[Cinema] Screenshots written to " + Folder);
        }

        /// <summary>
        /// Renders the delivered models in the greybox as task-12b-*.png: popcorn stand with a half-full bucket, projection room, hall
        /// with house lights, hall during a film from the back and from the aisle, phone talkers, a spill. Poses come from the clips
        /// through the Animator and the film image from the real FilmScreen drawing code, so no running game is needed.
        /// Batch: tools/unity.ps1 -Method Cinema.Editor.ScreenshotTool.CaptureModels -Graphics
        /// </summary>
        public static void CaptureModels()
        {
            EditorSceneManager.OpenScene(GreyboxProject.ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(Folder);
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            var config = new GameConfig();
            var holder = new GameObject("ScreenshotCamera");
            Camera camera = holder.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.03f, 0.04f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200f;
            camera.fieldOfView = 75f;
            camera.cullingMask &= ~(1 << GameLayers.PlayerArmsIndex);
            Shoot(camera, "warmup", new Vector3(13f, 1.6f, 0.6f), new Vector3(22f, 1.3f, 12f));
            // Before the film the screen shows its idle tint, like FilmScreen does.
            Renderer idleSurface = (Renderer)typeof(FilmScreen).GetField("surface", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(Object.FindFirstObjectByType<FilmScreen>());
            var idleMaterial = new Material(idleSurface.sharedMaterial);
            idleMaterial.SetColor("_BaseColor", new Color(.12f, .12f, .14f));
            idleMaterial.SetColor("_EmissionColor", new Color(.12f, .12f, .14f));
            idleSurface.sharedMaterial = idleMaterial;

            var spawned = new System.Collections.Generic.List<GameObject>();
            int looks = 0;
            GameObject Person(Vector3 position, Quaternion rotation, string clip, float normalized, bool bucket = false, bool phone = false)
            {
                GameObject go = Object.Instantiate(layout.CustomerPrefab, position, rotation, null);
                spawned.Add(go);
                var animator = go.GetComponentInChildren<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // the editor has no culling pass for a one-off pose
                animator.Rebind();
                animator.Play(clip, 0, normalized);
                animator.Update(0f);
                var customerLook = go.GetComponent<CustomerVisual>();
                customerLook.SelectBody(looks % 6);
                customerLook.SetLook(customerLook.ActiveBody.name == "Customer_Elder" ? (looks % 2 == 0 ? 4 : 9) : looks % 10);
                looks++;
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "PopcornBucket" && bucket)
                    {
                        t.gameObject.SetActive(true);
                        t.SetParent(go.transform, false);
                        t.localPosition = new Vector3(0, .525f, -.05f);
                        t.localScale = Vector3.one * .75f;
                    }
                    if (t.name == "Phone" && phone)
                    {
                        t.gameObject.SetActive(true);
                        // The same light values PhoneTalk.SetTalking applies in the game.
                        var glow = t.GetComponentInChildren<Light>();
                        glow.range = config.PhoneLightRange;
                        glow.intensity = config.PhoneLightIntensity;
                    }
                }
                return go;
            }

            // Popcorn stand from the player's eye, a half-full bucket in the hand.
            Vector3 popEye = layout.PopcornStand.position + Vector3.up * 1.6f;
            Quaternion popLook = Quaternion.LookRotation(new Vector3(layout.PopcornStand.position.x + .5f, 1.25f, 9f) - popEye);
            var bucketPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GreyboxPrefabs.Folder + "/Bucket.prefab");
            GameObject held = (GameObject)PrefabUtility.InstantiatePrefab(bucketPrefab);
            spawned.Add(held);
            held.transform.SetPositionAndRotation(popEye + popLook * new Vector3(.3f, -.3f, .6f), Quaternion.Euler(-50, popLook.eulerAngles.y, 0));
            Transform content = null;
            foreach (Transform t in held.GetComponentsInChildren<Transform>(true)) if (t.name == "Content") content = t;
            float fill = .5f;
            // the same math as Bucket.UpdateVisual
            Vector3 full = content.localScale;
            content.gameObject.SetActive(true);
            content.localScale = new Vector3(full.x, full.y * fill, full.z);
            content.localPosition = Vector3.up * (.02f + full.y * fill * .5f);
            Shoot(camera, "task-12b-popcorn-stand", popEye, popEye + popLook * Vector3.forward);
            Shoot(camera, "task-12b-popcorn-stand-wide", layout.PopcornStand.position + new Vector3(-1.2f, 1.6f, 2.2f), new Vector3(layout.PopcornStand.position.x + .5f, 1.1f, 9f));
            Clear(spawned);

            // Projection room.
            Shoot(camera, "task-12b-projection-room", new Vector3(10.2f, 1.7f, 24.6f), new Vector3(14.6f, 1.2f, 22f));
            Shoot(camera, "task-12b-projection-window", new Vector3(12.5f, 1.6f, 22f), new Vector3(16f, 1.5f, 22f));

            // Hall with house lights on and mixed seated customers.
            string[] seated = { "SitIdle", "Eat", "SitIdle", "PhoneSit", "Eat", "SitIdle" };
            for (int i = 0; i < layout.ActiveSeats.Length; i++)
            {
                if (i % 3 == 2) continue;
                Seat seat = layout.ActiveSeats[i];
                string clip = seated[i % seated.Length];
                Person(seat.SitPoint.position, seat.SitPoint.rotation, clip, (i * 0.37f) % 1f, clip == "Eat", clip == "PhoneSit");
            }
            Shoot(camera, "task-12b-hall-lights-aisle", new Vector3(30.5f, 1.6f, 17.2f), new Vector3(23f, 0.4f, 28f));
            Shoot(camera, "task-12b-hall-lights-back", new Vector3(24f, 1.7f, 17.6f), new Vector3(24f, 0.9f, 33f));

            // A spill on the hall floor.
            GameObject spill = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GreyboxPrefabs.Folder + "/Dirt.prefab"));
            spawned.Add(spill);
            spill.transform.SetPositionAndRotation(new Vector3(29.6f, GreyboxLayout.RowTop(1) + .02f, GreyboxLayout.RowMinZ(1) + 1f), Quaternion.Euler(0, 35, 0));
            Shoot(camera, "task-12b-spill", new Vector3(30.6f, 1.6f, GreyboxLayout.RowMinZ(1) - 1.2f), spill.transform.position);

            // The film: the house lights go out, the real film drawing code paints the screen, the screen glow lights the audience.
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.transform.parent != null && l.transform.parent.name == "HallLights") l.enabled = false;
            PaintFilm(Object.FindFirstObjectByType<FilmScreen>(), config, 1, 7f);
            Clear(spawned);
            for (int i = 0; i < layout.ActiveSeats.Length; i++)
            {
                if (i % 3 == 2) continue;
                Seat seat = layout.ActiveSeats[i];
                string clip = seated[i % seated.Length];
                Person(seat.SitPoint.position, seat.SitPoint.rotation, clip, (i * 0.37f) % 1f, clip == "Eat", clip == "PhoneSit");
            }
            Shoot(camera, "task-12b-film-back", new Vector3(24f, 1.7f, 17.6f), new Vector3(24f, 1.4f, 33f));
            Shoot(camera, "task-12b-film-aisle", new Vector3(30.5f, 1.6f, 17.2f), new Vector3(23f, 0.8f, 28f));
            Shoot(camera, "task-12b-phone-aisle", new Vector3(30.2f, 1.5f, 21f), layout.ActiveSeats[10].SitPoint.position + Vector3.up * .8f);
            Shoot(camera, "task-12b-phone-close", new Vector3(26.2f, 1.5f, 19.4f), layout.ActiveSeats[10].SitPoint.position + Vector3.up * .9f);
            Clear(spawned);

            // Phone talker alone in lit surroundings, for the hand position.
            Vector3 p = new Vector3(20f, 0, 6f);
            Person(p, Quaternion.Euler(0, 180, 0), "PhoneSit", .5f, false, true);
            Shoot(camera, "task-12b-phone-lit-front", p + new Vector3(0, 1.4f, -1.4f), p + Vector3.up * 1.2f);
            Shoot(camera, "task-12b-phone-lit-side", p + new Vector3(-1.4f, 1.4f, 0), p + Vector3.up * 1.2f);
            Clear(spawned);

            File.Delete(Path.Combine(Folder, "warmup.png"));
            Object.DestroyImmediate(holder);
            Debug.Log("[Cinema] Model screenshots written to " + Folder);
        }

        /// <summary>Draws film frame number film into the screen texture with the game's own drawing code, and lights the audience like FilmScreen does.</summary>
        private static void PaintFilm(FilmScreen screen, GameConfig config, int film, float time)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            Type type = typeof(FilmScreen);
            var texture = new Texture2D(192, 96, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = (Color32[])type.GetField("pixels", flags).GetValue(screen);
            type.GetMethod("Clear", flags).Invoke(screen, new object[] { (Color32)new Color(.025f, .035f, .09f) });
            string[] draw = { "Space", "Love", "Monster" };
            type.GetMethod(draw[film], flags).Invoke(screen, new object[] { time });
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            var surface = (Renderer)type.GetField("surface", flags).GetValue(screen);
            var material = new Material(surface.sharedMaterial);
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_EmissionMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_EmissionColor", Color.white);
            surface.sharedMaterial = material;

            var lamp = new GameObject("ScreenGlowPreview");
            lamp.transform.position = surface.bounds.center - screen.transform.forward * config.FilmLightAudienceOffset;
            var glow = lamp.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.shadows = LightShadows.None;
            glow.range = config.FilmLightRange;
            glow.intensity = config.FilmLightIntensity;
            glow.color = Color.Lerp(new Color(.3f, .5f, 1), new Color(1, .35f, .45f), .5f);
        }

        private static void Clear(System.Collections.Generic.List<GameObject> list)
        {
            foreach (GameObject go in list) Object.DestroyImmediate(go);
            list.Clear();
        }

        private const int UiWidth = 1920;
        private const int UiHeight = 1080;

        /// <summary>
        /// Renders the HUD, day-end and pause screens over the greybox, in Turkish and English, to Game/Logs/shots/ui-*.png.
        /// Batch: tools/unity.ps1 -Method Cinema.Editor.ScreenshotTool.CaptureUi -Graphics
        /// </summary>
        public static void CaptureUi()
        {
            EditorSceneManager.OpenScene(GreyboxProject.ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(Folder);
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            var holder = new GameObject("ScreenshotCamera");
            Camera camera = holder.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.03f, 0.04f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200f;
            camera.fieldOfView = 75f;
            camera.cullingMask &= ~(1 << GameLayers.PlayerArmsIndex);

            bool hadLanguage = PlayerPrefs.HasKey(Loc.LanguagePref);
            string oldLanguage = PlayerPrefs.GetString(Loc.LanguagePref, "");
            var config = new GameConfig();
            PanelSettings baseSettings = GreyboxUi.CreatePanelSettings();

            Vector3 standEye = layout.BoxOfficeStand.position + Vector3.up * 1.6f;
            var customer = Object.Instantiate(layout.CustomerPrefab, layout.TicketQueue[0].position,
                Quaternion.LookRotation(layout.BoxOfficeStand.position - layout.TicketQueue[0].position), null);
            Vector3 customerHead = customer.transform.position + Vector3.up * 1.4f;
            Vector3 foyerEye = new Vector3(13f, 1.6f, 0.6f), foyerTarget = new Vector3(22f, 1.3f, 12f);
            Vector3 popcornEye = layout.PopcornStand.position + Vector3.up * 1.6f;
            Vector3 popcornTarget = layout.PopcornStand.position + new Vector3(0.3f, 1.2f, 2.5f);

            try
            {
                // The very first render of a batch run shows uninitialised materials, so render one throwaway frame.
                ShootUi(camera, baseSettings, "ui-warmup", foyerEye, foyerTarget, "Hud.uxml", root => { });
                File.Delete(Path.Combine(Folder, "ui-warmup.png"));
                foreach (string language in new[] { "tr", "en" })
                {
                    Loc.SetLanguage(language);
                    ShootUi(camera, baseSettings, $"ui-{language}-hud-desk", standEye, customerHead, "Hud.uxml", root =>
                    {
                        new HudView(root).Apply(new HudState
                        {
                            Visible = true, Day = 1, Session = 0, Sessions = 3, ClockKey = "hud.clock.box", ClockSeconds = 72,
                            Money = 20, HeldKey = "hud.held.None", BucketPercent = -1, PromptKey = "prompt.ticket_screen",
                            AltPromptKey = "", UsePromptKey = "", HintKey = "hint.ticket", MessageKey = "", Aiming = true
                        });
                    });
                    ShootUi(camera, baseSettings, $"ui-{language}-hud-popcorn", popcornEye, popcornTarget, "Hud.uxml", root =>
                    {
                        new HudView(root).Apply(new HudState
                        {
                            Visible = true, Day = 1, Session = 0, Sessions = 3, ClockKey = "hud.clock.box", ClockSeconds = 41,
                            Money = 50, HeldKey = "hud.held.Bucket", BucketPercent = 55, PromptKey = "",
                            AltPromptKey = "", UsePromptKey = "prompt.fill", HintKey = "hint.popcorn", MessageKey = "", Aiming = true
                        });
                    });
                    ShootUi(camera, baseSettings, $"ui-{language}-hud-late", foyerEye, foyerTarget, "Hud.uxml", root =>
                    {
                        new HudView(root).Apply(new HudState
                        {
                            Visible = true, Day = 2, Session = 1, Sessions = 3, ClockKey = "hud.clock.late", ClockSeconds = 14, Late = true,
                            Money = 130, HeldKey = "hud.held.Mop", BucketPercent = -1, PromptKey = "prompt.open_door",
                            AltPromptKey = "prompt.start_film", UsePromptKey = "", HintKey = "", MessageKey = "msg.open_door_first", Aiming = true
                        });
                    });
                    ShootUi(camera, baseSettings, $"ui-{language}-dayend", foyerEye, foyerTarget, "DayEnd.uxml", root =>
                    {
                        new DayEndView(root, config).Apply(new DayEndRecord
                        {
                            Day = 1, TicketIncome = 280, PopcornIncome = 78, Expenses = 133, Profit = 225, Average = 3.9f,
                            CommentKeys = new[] { "comment.GotPopcorn.2", "comment.PhoneNearby.1", "comment.NoPopcorn.2" }
                        });
                        root.Q("dayend").RemoveFromClassList("hidden");
                    });
                    ShootUi(camera, baseSettings, $"ui-{language}-dayend-loss", foyerEye, foyerTarget, "DayEnd.uxml", root =>
                    {
                        new DayEndView(root, config).Apply(new DayEndRecord
                        {
                            Day = 12, TicketIncome = 30, PopcornIncome = 12, Expenses = 122, Profit = -80, Average = 1.7f,
                            CommentKeys = new[] { "comment.QueueTooLong.1" }
                        });
                        root.Q("dayend").RemoveFromClassList("hidden");
                    });
                    ShootUi(camera, baseSettings, $"ui-{language}-pause", foyerEye, foyerTarget, "Pause.uxml", root =>
                    {
                        var view = new PauseView(root, config.MouseSensitivityMin, config.MouseSensitivityMax);
                        view.SetSensitivity(config.MouseSensitivity);
                        view.Refresh();
                        view.SetVisible(true);
                    });
                }
            }
            finally
            {
                if (hadLanguage) PlayerPrefs.SetString(Loc.LanguagePref, oldLanguage); else PlayerPrefs.DeleteKey(Loc.LanguagePref);
                Loc.Reload();
                Object.DestroyImmediate(customer);
                Object.DestroyImmediate(holder);
            }
            Debug.Log("[Cinema] UI screenshots written to " + Folder);
        }

        /// <summary>Renders the greybox from a camera, then lets a UI Toolkit panel draw its screen on top of the same image.</summary>
        private static void ShootUi(Camera camera, PanelSettings baseSettings, string name, Vector3 position, Vector3 target,
            string uxml, Action<VisualElement> build, int width = UiWidth, int height = UiHeight)
        {
            camera.transform.position = position;
            camera.transform.rotation = Quaternion.LookRotation(target - position, Vector3.up);
            var texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = texture;
            camera.aspect = (float)width / height;
            camera.GetComponentInParent<PlayerArmsCamera>()?.Synchronize();
            if (RenderPipelineManager.currentPipeline == null) camera.Render();
            RenderPipeline.StandardRequest request = new RenderPipeline.StandardRequest { destination = texture };
            RenderPipeline.SubmitRenderRequest(camera, request);
            camera.targetTexture = null;

            PanelSettings settings = Object.Instantiate(baseSettings);
            settings.targetTexture = texture;
            settings.clearColor = false;
            var go = new GameObject("UiShot");
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(GreyboxUi.Folder + "/" + uxml);
            go.SetActive(true);

            Type utility = typeof(VisualElement).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility");
            MethodInfo update = utility.GetMethod("UpdatePanels", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < 3; i++) update.Invoke(null, null);
            build(document.rootVisualElement);
            for (int i = 0; i < 3; i++) update.Invoke(null, null);
            // The player loop does not run in a batch editor method, so build the draw commands and draw the panel by hand, once.
            MethodInfo repaintPanel = utility.GetMethod("RepaintPanel", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo renderPanel = utility.GetMethod("RenderPanel", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            repaintPanel.Invoke(null, new object[] { document.rootVisualElement.panel });
            renderPanel.Invoke(null, new object[] { document.rootVisualElement.panel, true });

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), image.EncodeToPNG());
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(settings);
            texture.Release();
            Object.DestroyImmediate(texture);
        }

        /// <summary>The player's view in the hall with the flashlight on, aimed at the floor and seats.</summary>
        private static void FlashlightShot(Camera camera)
        {
            Vector3 eye = new Vector3(27.5f, 1.6f, 18.2f);
            Quaternion look = Quaternion.LookRotation(new Vector3(24f, -0.4f, 26f) - eye);
            HeldTool flashlight = Object.FindObjectsByType<HeldTool>(FindObjectsSortMode.None)[0];
            foreach (HeldTool tool in Object.FindObjectsByType<HeldTool>(FindObjectsSortMode.None))
                if (tool.Type == ToolType.Flashlight) flashlight = tool;
            Light beam = flashlight.GetComponentInChildren<Light>(true);
            Vector3 oldPosition = flashlight.transform.position;
            Quaternion oldRotation = flashlight.transform.rotation;

            flashlight.transform.SetPositionAndRotation(eye + look * new Vector3(0.3f, -0.3f, 0.6f), look);
            beam.enabled = true;
            Shoot(camera, "player-flashlight", eye, eye + look * Vector3.forward);
            beam.enabled = false;
            flashlight.transform.SetPositionAndRotation(oldPosition, oldRotation);
        }

        private static void Shoot(Camera camera, string name, Vector3 position, Vector3 target, Vector3? up = null,
            int width = Width, int height = Height)
        {
            camera.transform.position = position;
            camera.transform.rotation = Quaternion.LookRotation(target - position, up ?? Vector3.up);

            var texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = texture;
            // StandardRequest renders the complete URP camera stack, including the depth-clearing arms overlay.
            if (UnityEngine.Rendering.RenderPipelineManager.currentPipeline == null) camera.Render(); // initialise the batch graphics pipeline
            var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = texture };
            if (!UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(camera, request))
                throw new InvalidOperationException("The active render pipeline cannot capture camera stacks.");
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), image.EncodeToPNG());
            Object.DestroyImmediate(image);
            texture.Release();
            Object.DestroyImmediate(texture);
        }
    }
}
