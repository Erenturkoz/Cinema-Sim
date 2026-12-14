using System;
using System.IO;
using System.Reflection;
using Cinema.Core;
using Cinema.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Cinema.Editor
{
    /// <summary>
    /// Renders fixed views of the greybox to Game/Logs/shots/.
    /// Batch: tools/unity.ps1 -Method Cinema.Editor.ScreenshotTool.Capture -Graphics
    /// </summary>
    public static class ScreenshotTool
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
        /// Renders the delivered models in the greybox: the desk queue, the hall from the aisle and from behind, a phone talker in the dark.
        /// Poses come from the clips through the Animator, so this shows what the customers look like without running the game.
        /// Batch: tools/unity.ps1 -Method Cinema.Editor.ScreenshotTool.CaptureModels -Graphics
        /// </summary>
        public static void CaptureModels()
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
            Shoot(camera, "warmup", new Vector3(13f, 1.6f, 0.6f), new Vector3(22f, 1.3f, 12f));

            var spawned = new System.Collections.Generic.List<GameObject>();
            GameObject Person(Vector3 position, Quaternion rotation, string clip, float normalized, bool bucket = false, bool phone = false)
            {
                GameObject go = Object.Instantiate(layout.CustomerPrefab, position, rotation, null);
                spawned.Add(go);
                var animator = go.GetComponentInChildren<Animator>();
                animator.Rebind();
                animator.Play(clip, 0, normalized);
                animator.Update(0f);
                Transform b = go.transform.Find("Visual").GetComponentInChildren<Transform>(true);
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "PopcornBucket" && bucket)
                    {
                        t.gameObject.SetActive(true);
                        t.SetParent(go.transform, false);
                        t.localPosition = new Vector3(0, .525f, -.05f);
                        t.localScale = Vector3.one * .75f;
                    }
                    if (t.name == "Phone" && phone) t.gameObject.SetActive(true);
                }
                return go;
            }

            // Desk queue seen from the player's eye.
            Quaternion toDesk = Quaternion.LookRotation(layout.BoxOfficeStand.position - layout.TicketQueue[0].position);
            string[] queueClips = { "Idle", "Idle", "Angry", "Idle" };
            for (int i = 0; i < 4; i++)
                Person(layout.TicketQueue[i].position, toDesk, queueClips[i], .25f * i);
            foreach (var d in Object.FindObjectsByType<Cinema.Game.TicketDesk>(FindObjectsSortMode.None))
            {
                Transform ticket = d.transform.Find("Visual/Ticket");
                if (ticket != null) { ticket.gameObject.SetActive(true); ticket.localPosition = new Vector3(-.8f, 1.215f, .142f); }
            }
            Vector3 eye = layout.BoxOfficeStand.position + Vector3.up * 1.6f;
            Shoot(camera, "task-12-desk-queue", eye, layout.TicketQueue[0].position + Vector3.up * 1.0f);
            Shoot(camera, "task-12-desk-queue-wide", eye + new Vector3(1.2f, 0, 0), layout.TicketQueue[1].position + Vector3.up * 0.9f);
            Clear(spawned);

            // A foyer with a walker.
            Person(new Vector3(20f, 0, 6f), Quaternion.Euler(0, 40, 0), "Walk", .3f);
            GameObject holder2 = Person(new Vector3(21.5f, 0, 6.5f), Quaternion.Euler(0, 200, 0), "Idle", .5f);
            foreach (Transform t in holder2.GetComponentsInChildren<Transform>(true))
                if (t.name == "PopcornBucket") { t.gameObject.SetActive(true); t.localPosition = new Vector3(0, -.05f, .08f); t.rotation = holder2.transform.rotation; }
            Shoot(camera, "task-12-foyer-bucket", new Vector3(19.5f, 1.4f, 4.0f), new Vector3(21.5f, 1.0f, 6.5f));
            Shoot(camera, "task-12-foyer", new Vector3(13f, 1.6f, 0.6f), new Vector3(21f, 1.0f, 6.3f));
            Clear(spawned);

            // Hall with mixed seated customers.
            string[] seated = { "SitIdle", "Eat", "SitIdle", "PhoneSit", "Eat", "SitIdle" };
            for (int i = 0; i < layout.Seats.Length; i++)
            {
                if (i % 3 == 2) continue;
                Seat seat = layout.Seats[i];
                string clip = seated[i % seated.Length];
                Person(seat.SitPoint.position, seat.SitPoint.rotation, clip, (i * 0.37f) % 1f, clip == "Eat", clip == "PhoneSit");
            }
            Shoot(camera, "task-12-hall-aisle", new Vector3(30.5f, 1.6f, 17.2f), new Vector3(23f, 0.4f, 28f));
            Shoot(camera, "task-12-hall-from-back", new Vector3(24f, 1.7f, 17.6f), new Vector3(24f, 0.6f, 33f));
            Shoot(camera, "task-12-seat-close", new Vector3(22f, 1.5f, 20.3f), layout.Seats[10].SitPoint.position + Vector3.up * .8f);

            // The same hall with the lights off: phones are the only glow.
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type != LightType.Spot && l.transform.GetComponentInParent<Cinema.Game.Customer>() == null) l.enabled = false;
            RenderSettings.ambientIntensity = .05f;
            Shoot(camera, "task-12-phone-dark", new Vector3(30.5f, 1.6f, 17.2f), new Vector3(23f, 0.4f, 28f));
            Shoot(camera, "task-12-phone-dark-close", new Vector3(26.0f, 1.5f, 20.0f), layout.Seats[10].SitPoint.position + Vector3.up * .8f);
            Clear(spawned);

            File.Delete(Path.Combine(Folder, "warmup.png"));
            Object.DestroyImmediate(holder);
            Debug.Log("[Cinema] Model screenshots written to " + Folder);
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
                            Money = 20, HeldKey = "hud.held.None", BucketPercent = -1, PromptKey = "prompt.print_ticket",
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
                        new DayEndView(root, config).Apply(new DayEndData
                        {
                            Day = 1, TicketIncome = 280, PopcornIncome = 78, Expenses = 133, Profit = 225, Average = 3.9f,
                            CommentKeys = new[] { "comment.GotPopcorn.2", "comment.PhoneNearby.1", "comment.NoPopcorn.2" }
                        });
                        root.Q("dayend").RemoveFromClassList("hidden");
                    });
                    ShootUi(camera, baseSettings, $"ui-{language}-dayend-loss", foyerEye, foyerTarget, "DayEnd.uxml", root =>
                    {
                        new DayEndView(root, config).Apply(new DayEndData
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
            string uxml, Action<VisualElement> build)
        {
            camera.transform.position = position;
            camera.transform.rotation = Quaternion.LookRotation(target - position, Vector3.up);
            var texture = new RenderTexture(UiWidth, UiHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = texture;
            camera.Render();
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
            var image = new Texture2D(UiWidth, UiHeight, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, UiWidth, UiHeight), 0, 0);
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

        private static void Shoot(Camera camera, string name, Vector3 position, Vector3 target, Vector3? up = null)
        {
            camera.transform.position = position;
            camera.transform.rotation = Quaternion.LookRotation(target - position, up ?? Vector3.up);

            var texture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = texture;
            camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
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
