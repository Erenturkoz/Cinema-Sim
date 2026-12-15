using UnityEngine;
using UnityEngine.UIElements;

namespace Cinema.Game
{
    /// <summary>Pause.uxml: resume, language, mouse sensitivity, quit.</summary>
    public class PauseView
    {
        private readonly VisualElement root;
        private readonly VisualElement screen;
        private readonly PauseSlider sensitivity, volume;

        public event System.Action ContinueClicked;
        public event System.Action QuitClicked;
        public event System.Action<string> LanguageChosen;
        public event System.Action<float> SensitivityChanged;
        public event System.Action<float> VolumeChanged;

        public PauseView(VisualElement root, float min, float max)
        {
            this.root = root;
            screen = root.Q("pause");
            root.Q<Button>("continue").clicked += () => ContinueClicked?.Invoke();
            root.Q<Button>("quit").clicked += () => QuitClicked?.Invoke();
            root.Q<Button>("lang-tr").clicked += () => LanguageChosen?.Invoke(Loc.Turkish);
            root.Q<Button>("lang-en").clicked += () => LanguageChosen?.Invoke(Loc.English);
            sensitivity = new PauseSlider(root, "slider", "v-sensitivity", min, max,
                r => Mathf.Lerp(1, 10, r).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            volume = new PauseSlider(root, "volume", "v-volume", 0, 1, r => (r * 100).ToString("0"));
            sensitivity.Changed += v => SensitivityChanged?.Invoke(v);
            volume.Changed += v => VolumeChanged?.Invoke(v);
        }

        public bool IsVisible => !screen.ClassListContains("hidden");
        public float Sensitivity => sensitivity.Value;
        public void SetVisible(bool visible)
        {
            if (!visible)
            {
                sensitivity.Release(); volume.Release();
                (root.focusController?.focusedElement as Focusable)?.Blur();
            }
            screen.EnableInClassList("hidden", !visible);
        }

        public void SetSensitivity(float v) => sensitivity.Set(v);
        public void SetVolume(float v) => volume.Set(v);
        public void DragVolumeToRatio(float ratio) => volume.DragToRatio(ratio);
        public void DragToRatio(float ratio) => sensitivity.DragToRatio(ratio);

        public void Refresh()
        {
            root.Q<Label>("title").text = Loc.T("pause.title");
            root.Q<Button>("continue").text = Loc.T("pause.continue");
            root.Q<Label>("l-language").text = Loc.T("pause.language");
            root.Q<Button>("lang-tr").text = Loc.T("pause.lang.tr");
            root.Q<Button>("lang-en").text = Loc.T("pause.lang.en");
            root.Q("lang-tr").EnableInClassList("on", Loc.Language == Loc.Turkish);
            root.Q("lang-en").EnableInClassList("on", Loc.Language == Loc.English);
            root.Q<Label>("l-sensitivity").text = Loc.T("pause.sensitivity");
            root.Q<Label>("l-volume").text = Loc.T("pause.volume");
            root.Q<Button>("quit").text = Loc.T("pause.quit");
            root.Q<Label>("hint").text = Loc.T("pause.hint");
            root.Q<Label>("restart-note").text = Loc.T("pause.restart");
        }

    }

    /// <summary>Shared pointer control and appearance for sensitivity and volume.</summary>
    internal sealed class PauseSlider
    {
        private readonly VisualElement hit, rail, fill, knob;
        private readonly Label label;
        private readonly float min, max;
        private readonly System.Func<float, string> format;
        private int pointer = -1;
        public float Value { get; private set; }
        public event System.Action<float> Changed;

        public PauseSlider(VisualElement root, string prefix, string valueName, float min, float max, System.Func<float, string> format)
        {
            this.min = min; this.max = max; this.format = format;
            hit = root.Q(prefix + "-hit"); rail = root.Q(prefix + "-rail");
            fill = root.Q(prefix + "-fill"); knob = root.Q(prefix + "-knob"); label = root.Q<Label>(valueName);
            hit.focusable = false;
            hit.RegisterCallback<PointerDownEvent>(OnDown);
            hit.RegisterCallback<PointerMoveEvent>(e => { if (pointer == e.pointerId) Drag(e.position); });
            hit.RegisterCallback<PointerUpEvent>(e => Release());
            hit.RegisterCallback<PointerCaptureOutEvent>(_ => pointer = -1);
        }

        public void Set(float v)
        {
            Value = Mathf.Clamp(v, min, max);
            float ratio = Mathf.InverseLerp(min, max, Value);
            var percent = Length.Percent(ratio * 100);
            fill.style.width = percent; knob.style.left = percent;
            label.text = format(ratio);
        }

        public void Release()
        {
            int captured = pointer; pointer = -1;
            if (captured >= 0 && hit.HasPointerCapture(captured)) hit.ReleasePointer(captured);
            hit.Blur();
        }

        private void OnDown(PointerDownEvent e)
        {
            pointer = e.pointerId;
            hit.CapturePointer(e.pointerId);
            Drag(e.position);
            e.StopPropagation();
        }

        private void Drag(Vector2 panelPosition)
        {
            float width = rail.resolvedStyle.width;
            if (width <= 1f) return;
            DragToRatio(rail.WorldToLocal(panelPosition).x / width);
        }

        /// <summary>Moves the slider to a position between 0 (slowest) and 1 (fastest), as a drag would.</summary>
        public void DragToRatio(float ratio)
        {
            Set(Mathf.Lerp(min, max, Mathf.Clamp01(ratio)));
            Changed?.Invoke(Value);
        }
    }

    /// <summary>Shows the pause screen while the game is paused and wires its controls to the game.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class PausePanel : MonoBehaviour
    {
        private PauseView view;
        private CinemaGame game;
        private DayEndPanel dayEnd;

        public PauseView View => view;

        private void Start()
        {
            game = CinemaGame.Instance;
            var config = game.Config;
            view = new PauseView(GetComponent<UIDocument>().rootVisualElement, config.MouseSensitivityMin, config.MouseSensitivityMax);
            view.SetSensitivity(config.MouseSensitivity);
            view.SetVolume(AudioHub.Instance.Volume);
            view.VolumeChanged += value => AudioHub.Instance.SetVolume(value);
            view.Refresh();
            view.ContinueClicked += () => game.SetPaused(false);
            view.QuitClicked += Quit;
            view.LanguageChosen += Loc.SetLanguage;
            view.SensitivityChanged += game.SetSensitivity;
            game.PauseChanged += OnPauseChanged;
            game.EscapePressed += OnEscape;
            Loc.Changed += view.Refresh;
            dayEnd = FindFirstObjectByType<DayEndPanel>();
            OnPauseChanged(game.Paused);
        }

        private void OnDestroy()
        {
            if (game != null) { game.PauseChanged -= OnPauseChanged; game.EscapePressed -= OnEscape; }
            if (view != null) Loc.Changed -= view.Refresh;
        }

        private void OnPauseChanged(bool paused)
        {
            view.SetVisible(paused && !game.WaitingInMenu);
            if (paused) { view.SetSensitivity(game.Config.MouseSensitivity); view.Refresh(); }
        }

        // Esc while a panel holds the input lock: on the day-end screen it opens and closes the pause screen.
        private void OnEscape()
        {
            if (game.WaitingInMenu || game.EscapeConsumed) return;
            if (game.Paused) game.SetPaused(false);
            // A shop Escape belongs to its Back action, regardless of component subscription order.
            else if (FindFirstObjectByType<ShopPanel>()?.IsOpen == true) return;
            else if (dayEnd != null && dayEnd.IsOpen) game.SetPaused(true);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
