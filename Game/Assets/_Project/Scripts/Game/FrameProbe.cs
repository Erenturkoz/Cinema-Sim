using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    /// <summary>
    /// Measures the frame rate of a real build: CinemaSimulator.exe -frameProbe result.txt (tools/frame-probe.ps1).
    /// Fills 30 seats without a player. Uses a temporary save folder, so the player's save is never touched.
    /// </summary>
    public sealed class FrameProbe : MonoBehaviour
    {
        private const string Argument = "-frameProbe";
        private const int Crowd = 30;
        private const float MeasureSeconds = 12;
        private readonly List<string> report = new List<string>();
        private string output;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartWhenAsked()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, Argument);
            if (at < 0 || at + 1 >= args.Length) return;

            string folder = Path.Combine(Application.temporaryCachePath, "frame-probe-" + Guid.NewGuid().ToString("N"));
            CinemaGame.SaveFolderOverride = folder;
            CinemaGame.MenuEnabled = false;
            new SaveStore(folder).Write(new SaveData
            {
                Version = SaveData.CurrentVersion, Day = 4, Cash = 10000, AtDayEnd = true,
                DayEnd = new DayEndRecord { Day = 4, Average = 3 },
                Upgrades = Enum.GetNames(typeof(Upgrade)), Staff = Enum.GetNames(typeof(StaffRole))
            });
            var probe = new GameObject("FrameProbe").AddComponent<FrameProbe>();
            probe.output = args[at + 1];
            DontDestroyOnLoad(probe.gameObject);
        }

        private void LateUpdate()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            AudioListener.volume = 0;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return null;
            yield return null;

            var game = CinemaGame.Instance;
            var spawner = game.Spawner;
            game.Config.BaseCustomers = new[] { Crowd };
            game.Config.CustomerCountVariation = 0;
            game.Config.DemandPerStar = 0;
            game.Config.PopcornShare = 0;
            game.Config.PatienceSeconds = 5000;
            game.Config.SpawnWindowSeconds = 10;
            report.Add($"{SystemInfo.graphicsDeviceName}, {Screen.width}x{Screen.height}, {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            game.Flow.StartNextDay();

            var player = FindFirstObjectByType<PlayerController>();
            var layout = spawner.Layout;
            player.TeleportTo(layout.BoxOfficeStand.position, 180);
            yield return new WaitForSeconds(14);
            yield return Measure("foyer, whole crowd queuing");

            FilmSession.Instance.Door.Interact(null);
            Time.timeScale = 4;
            float end = Time.time + 400;
            while (spawner.Seats.Seated.Count() < Crowd && Time.time < end) yield return null;
            Time.timeScale = 1;
            report.Add($"seated {spawner.Seats.Seated.Count()}/{Crowd}");

            FindFirstObjectByType<Projector>().TryStart();
            Bounds hall = FilmSession.Instance.HallBounds;
            float back = layout.ActiveSeats.Min(s => s.StandPoint.position.z);
            player.TeleportTo(new Vector3(hall.min.x + 1.2f, layout.ActiveSeats.Last().StandPoint.position.y + .1f, back), 0);
            player.LookAt(new Vector3(hall.center.x, 1, hall.center.z + 3));
            yield return new WaitForSeconds(2);
            yield return Measure("hall, film running");
            var torch = HeldTool.All.FirstOrDefault(t => t.Type == ToolType.Flashlight);
            if (torch != null) FindFirstObjectByType<Hand>().TryTake(torch);
            yield return new WaitForSeconds(1);
            yield return Measure("hall, film and flashlight");
            report.Add("phase " + game.Flow.Phase);
            ScreenCapture.CaptureScreenshot(Path.ChangeExtension(output, ".png"));
            yield return new WaitForSeconds(1);
            File.WriteAllLines(output, report);
            Application.Quit();
        }

        private IEnumerator Measure(string name)
        {
            var frames = new List<float>(4096);
            for (float left = MeasureSeconds; left > 0; left -= Time.unscaledDeltaTime)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime);
            }
            frames.Sort();
            float average = frames.Count / frames.Sum();
            float slow = 1 / frames[(int)(frames.Count * .99f)];
            report.Add(FormattableString.Invariant($"{name}: average {average:0} fps, slowest 1% {slow:0} fps, worst frame {frames[^1] * 1000:0.0} ms"));
        }
    }
}
