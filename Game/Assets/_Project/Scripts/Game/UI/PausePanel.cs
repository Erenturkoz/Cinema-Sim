using UnityEngine;
using UnityEngine.UIElements;

namespace Cinema.Game
{
    /// <summary>Pause.uxml: resume, language, mouse sensitivity, quit.</summary>
    public class PauseView
    {
        private readonly VisualElement root;
        private readonly VisualElement screen;
        private readonly VisualElement hit;
        private readonly VisualElement rail;
        private readonly float min, max;
        private bool dragging;
        private float value;

        public event System.Action ContinueClicked;
        public event System.Action QuitClicked;
        public event System.Action<string> LanguageChosen;
        public event System.Action<float> SensitivityChanged;

        public PauseView(VisualElement root, float min, float max)
        {
            this.root = root;
            screen = root.Q("pause");
            this.min = min; this.max = max;
            root.Q<Button>("continue").clicked += () => ContinueClicked?.Invoke();
            root.Q<Button>("quit").clicked += () => QuitClicked?.Invoke();
            root.Q<Button>("lang-tr").clicked += () => LanguageChosen?.Invoke(Loc.Turkish);
            root.Q<Button>("lang-en").clicked += () => LanguageChosen?.Invoke(Loc.English);
            hit = root.Q("slider-hit");
            rail = root.Q("slider-rail");
            hit.RegisterCallback<PointerDownEvent>(OnDown);
            hit.RegisterCallback<PointerMoveEvent>(OnMove);
            hit.RegisterCallback<PointerUpEvent>(OnUp);
            hit.RegisterCallback<PointerCaptureOutEvent>(_ => dragging = false);
        }

        public bool IsVisible => !screen.ClassListContains("hidden");
        public float Sensitivity => value;
        public void SetVisible(bool visible) => screen.EnableInClassList("hidden", !visible);

        public void SetSensitivity(float v)
        {
            value = Mathf.Clamp(v, min, max);
            float ratio = Mathf.InverseLerp(min, max, value);
            var percent = new Length(ratio * 100f, LengthUnit.Percent);
            root.Q("slider-fill").style.width = percent;
            root.Q("slider-knob").style.left = percent;
            root.Q<Label>("v-sensitivity").text = Mathf.Lerp(1f, 10f, ratio).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }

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
        }

        private void OnDown(PointerDownEvent e)
        {
            dragging = true;
            hit.CapturePointer(e.pointerId);
            Drag(e.position);
            e.StopPropagation();
        }
        private void OnMove(PointerMoveEvent e) { if (dragging) Drag(e.position); }
        private void OnUp(PointerUpEvent e)
        {
            if (!dragging) return;
            dragging = false;
            hit.ReleasePointer(e.pointerId);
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
            SetSensitivity(Mathf.Lerp(min, max, Mathf.Clamp01(ratio)));
            SensitivityChanged?.Invoke(value);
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
            var volume = GetComponent<UIDocument>().rootVisualElement.Q<Slider>("volume");
            volume.SetValueWithoutNotify(AudioHub.Instance.Volume);
            volume.RegisterValueChangedCallback(e => AudioHub.Instance.SetVolume(e.newValue));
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
            view.SetVisible(paused);
            if (paused) { view.SetSensitivity(game.Config.MouseSensitivity); view.Refresh(); }
        }

        // Esc while a panel holds the input lock: on the day-end screen it opens and closes the pause screen.
        private void OnEscape()
        {
            if (game.Paused) game.SetPaused(false);
            else if (dayEnd != null && dayEnd.IsOpen) game.SetPaused(true);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
