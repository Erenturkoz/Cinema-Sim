using Cinema.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cinema.Game
{
    /// <summary>Everything the HUD shows, as plain values. Keys are loc keys; the view turns them into text.</summary>
    public struct HudState
    {
        public bool Visible;
        public int Day, Session, Sessions;
        public string ClockKey;
        public int ClockSeconds;
        public bool Late;
        public int Money, TicketPrice;
        public string HeldKey;
        public int BucketPercent; // -1 when the hand holds no bucket
        public string PromptKey, AltPromptKey, UsePromptKey;
        public string HintKey, MessageKey;
        public bool Aiming, CursorFree; // no crosshair while the mouse points

        public bool Same(in HudState o) =>
            Visible == o.Visible && Day == o.Day && Session == o.Session && Sessions == o.Sessions &&
            ClockKey == o.ClockKey && ClockSeconds == o.ClockSeconds && Late == o.Late && Money == o.Money &&
            TicketPrice == o.TicketPrice &&
            HeldKey == o.HeldKey && BucketPercent == o.BucketPercent && PromptKey == o.PromptKey &&
            AltPromptKey == o.AltPromptKey && UsePromptKey == o.UsePromptKey && HintKey == o.HintKey &&
            MessageKey == o.MessageKey && Aiming == o.Aiming && CursorFree == o.CursorFree;
    }

    /// <summary>Draws a HudState into Hud.uxml. Knows nothing about the game, so screenshots can feed it sample data.</summary>
    public class HudView
    {
        private readonly VisualElement root;
        private readonly VisualElement screen;
        private HudState last;
        private bool hasState;
        private int troubleRevision = -1;
        private static readonly string[] Symptoms = { "hud.trouble.projector", "hud.trouble.spill", "hud.trouble.phone" };
        private static readonly string[] Guides = { "hint.projector", "hint.spill", "hint.phone" };

        public void ShowTrouble(ProblemRunner runner, bool refresh = false)
        {
            if (!refresh && troubleRevision == runner.Revision) return;
            troubleRevision = runner.Revision;
            var card = root.Q("trouble");
            card.EnableInClassList("hidden", runner.ActiveCount == 0);
            for (int i = 0; i < runner.ActiveCount; i++)
            {
                if (card.childCount <= i * 2)
                {
                    var symptom = new Label { name = "trouble-" + i, pickingMode = PickingMode.Ignore };
                    var guide = new Label { name = "trouble-hint-" + i, pickingMode = PickingMode.Ignore };
                    symptom.AddToClassList("trouble-symptom");
                    guide.AddToClassList("trouble-guide");
                    card.Add(symptom);
                    card.Add(guide);
                }
                int type = (int)runner.TypeAt(i);
                var title = (Label)card[i * 2];
                var hint = (Label)card[i * 2 + 1];
                title.text = Loc.T(Symptoms[type]);
                title.RemoveFromClassList("hidden");
                hint.text = Loc.T(Guides[type]);
                hint.EnableInClassList("hidden", !runner.ShowHintAt(i));
            }
            for (int i = runner.ActiveCount * 2; i < card.childCount; i++) card[i].AddToClassList("hidden");
        }

        public HudView(VisualElement root)
        {
            this.root = root;
            root.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            screen = root.Q("hud");
            root.Q("mouse-icon").generateVisualContent += mgc => UiDraw.MouseIcon(mgc, mgc.visualElement.contentRect);
        }

        public static string FormatClock(int seconds) => string.Format("{0}:{1:00}", seconds / 60, seconds % 60);

        public void Apply(in HudState s)
        {
            last = s; hasState = true;
            screen.EnableInClassList("hidden", !s.Visible);
            root.Q<Label>("day-label").text = Loc.T("hud.day", s.Day) + "  ·  " + Loc.T("hud.session", s.Session + 1, s.Sessions);
            root.Q<Label>("clock-label").text = Loc.T(s.ClockKey ?? "hud.clock.box");
            root.Q<Label>("clock-time").text = (s.Late ? "+" : "") + FormatClock(s.ClockSeconds);
            root.Q("clock-card").EnableInClassList("late", s.Late);
            root.Q<Label>("money-label").text = Loc.T("hud.money");
            root.Q<Label>("money").text = s.Money + " $";
            root.Q<Label>("held-label").text = Loc.T("hud.held");
            root.Q<Label>("held").text = Loc.T(s.HeldKey ?? "hud.held.None");
            root.Q("row-drop").EnableInClassList("hidden", string.IsNullOrEmpty(s.HeldKey) || s.HeldKey == "hud.held.None");
            root.Q<Label>("text-drop").text = Loc.T("hud.drop");
            bool bucket = s.BucketPercent >= 0;
            root.Q("bucket-bar").EnableInClassList("hidden", !bucket);
            root.Q("bucket-fill").style.width = new Length(Mathf.Clamp(s.BucketPercent, 0, 100), LengthUnit.Percent);

            root.Q("crosshair").EnableInClassList("aiming", s.Aiming);
            root.Q("crosshair").EnableInClassList("hidden", s.CursorFree);
            SetPrompt("row-e", "text-e", s.PromptKey);
            SetPrompt("row-f", "text-f", s.AltPromptKey);
            SetPrompt("row-use", "text-use", s.UsePromptKey);
            root.Q<Label>("text-hold").text = Loc.T("hud.hold");

            bool hint = !string.IsNullOrEmpty(s.HintKey);
            root.Q("hint").EnableInClassList("hidden", !hint);
            if (hint) root.Q<Label>("hint-text").text = Loc.T(s.HintKey);
            bool message = !string.IsNullOrEmpty(s.MessageKey);
            root.Q("toast").EnableInClassList("hidden", !message);
            if (message) root.Q<Label>("toast-text").text = Loc.T(s.MessageKey);
        }

        /// <summary>Draws the last state again, after the language changed.</summary>
        public void Refresh() { if (hasState) Apply(last); }

        private void SetPrompt(string row, string label, string key)
        {
            bool shown = !string.IsNullOrEmpty(key);
            var element = root.Q(row);
            element.EnableInClassList("hidden", !shown);
            bool refusal = shown && (key == "prompt.need_bucket" || key == "prompt.need_mop" || key == "prompt.need_repair_kit" ||
                key == "prompt.hands_full" || key == "prompt.no_customer");
            element.Q(className: "keycap").EnableInClassList("hidden", refusal);
            var text = root.Q<Label>(label);
            text.EnableInClassList("muted", refusal);
            if (row == "row-use") root.Q("text-hold").EnableInClassList("hidden", refusal);
            if (shown) text.text = key == "prompt.sell_at_door" ? Loc.T(key, last.TicketPrice) : Loc.T(key);
        }
    }

    /// <summary>Gathers the HUD state from the game every frame and hands it to the view.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class Hud : MonoBehaviour
    {
        private const float MessageSeconds = 3f;
        private HudView view;
        private CinemaGame game;
        private Interactor interactor;
        private TicketPanel ticketPanel;
        private HudState current;
        private string message = "";
        private float messageUntil;

        public HudView View => view;
        public string CurrentHintKey => HintFor(CinemaGame.Instance);

        // Morning messages are raised by CinemaGame.Start at execution order -100.
        private void Awake()
        {
            game = CinemaGame.Instance;
            game.MessageShown += OnMessage;
        }

        private void Start()
        {
            game = CinemaGame.Instance;
            ticketPanel = FindFirstObjectByType<TicketPanel>();
            view = new HudView(GetComponent<UIDocument>().rootVisualElement);
            Loc.Changed += OnLanguageChanged;
        }

        private void OnDestroy()
        {
            if (game != null) game.MessageShown -= OnMessage;
            Loc.Changed -= OnLanguageChanged;
        }

        private void OnLanguageChanged()
        {
            view?.Refresh();
            if (FilmSession.Instance != null) view?.ShowTrouble(FilmSession.Instance.Problems, true);
        }

        private void OnMessage(string key)
        {
            message = key;
            messageUntil = Time.unscaledTime + MessageSeconds;
        }

        private void LateUpdate()
        {
            if (view == null || game == null) return;
            if (interactor == null) interactor = FindFirstObjectByType<Interactor>();
            HudState state = Gather();
            view.ShowTrouble(FilmSession.Instance.Problems);
            if (!state.Same(current)) { current = state; view.Apply(state); }
        }

        private HudState Gather()
        {
            DayFlow flow = game.Flow;
            GameConfig config = game.Config;
            var s = new HudState
            {
                Visible = flow.Phase != DayPhase.Summary,
                Day = flow.Day, Session = flow.Session, Sessions = config.BaseCustomers.Length,
                Money = game.Ledger.TicketIncome + game.Ledger.PopcornIncome,
                TicketPrice = config.TicketPrice,
                HeldKey = "hud.held.None", BucketPercent = -1,
                PromptKey = "", AltPromptKey = "", UsePromptKey = "",
                HintKey = HintFor(game),
                MessageKey = Time.unscaledTime < messageUntil ? message : ""
            };
            switch (flow.Phase)
            {
                case DayPhase.BoxOffice:
                    float left = config.BoxOfficeSeconds - flow.Elapsed;
                    s.Late = left < 0;
                    s.ClockKey = s.Late ? "hud.clock.late" : "hud.clock.box";
                    s.ClockSeconds = Mathf.CeilToInt(Mathf.Abs(left));
                    break;
                case DayPhase.Film:
                    s.ClockKey = "hud.clock.film";
                    s.ClockSeconds = Mathf.CeilToInt(config.FilmSeconds - flow.Elapsed);
                    break;
                default:
                    s.ClockKey = flow.Session == config.BaseCustomers.Length - 1 ? "hud.clock.day_end" : "hud.clock.cleanup";
                    s.ClockSeconds = Mathf.CeilToInt(config.CleanupSeconds - flow.Elapsed);
                    break;
            }
            if (interactor != null)
            {
                Hand hand = interactor.Hand;
                s.HeldKey = HeldKey(hand.Held);
                Bucket bucket = hand.Current != null ? hand.Current.GetComponent<Bucket>() : null;
                if (bucket != null) s.BucketPercent = Mathf.RoundToInt(Mathf.Clamp01(bucket.Fill.Fill) * 100f);
                if (!game.CursorFree)
                {
                    s.PromptKey = interactor.PromptKey; s.AltPromptKey = interactor.AltPromptKey; s.UsePromptKey = interactor.UsePromptKey;
                    s.Aiming = interactor.Target != null || interactor.UsePromptKey.Length > 0;
                }
            }
            s.CursorFree = game.CursorFree;
            s.Visible = s.Visible && !game.Paused &&
                (!game.InputLocked || FilmSession.Instance?.Problems.Panel.IsOpen == true || ticketPanel?.IsOpen == true);
            return s;
        }

        public static string HeldKey(ToolType tool)
        {
            switch (tool)
            {
                case ToolType.Flashlight: return "hud.held.Flashlight";
                case ToolType.Mop: return "hud.held.Mop";
                case ToolType.Bucket: return "hud.held.Bucket";
                case ToolType.RepairKit: return "hud.held.RepairKit";
                default: return "hud.held.None";
            }
        }

        /// <summary>The one-line tip for the very first session of the first day; each tip goes away once its job is done.</summary>
        public static string HintFor(CinemaGame game)
        {
            if (game == null) return "";
            if (game.Spawner.ShowSneakerHint) return "hint.sneaker";
            if (game.Flow.Day != 1 || game.Flow.Session != 0) return "";
            FilmSession session = FilmSession.Instance;
            if (game.Flow.Phase == DayPhase.BoxOffice)
            {
                string start = session != null && session.Door.IsOpen ? "hint.film" : "hint.door";
                if (game.Flow.Elapsed > game.Config.BoxOfficeSeconds) return start;
                var spawner = game.Spawner;
                bool tickets = spawner.RemainingToSpawn > 0;
                bool popcorn = false;
                for (int i = 0; i < spawner.Customers.Count; i++)
                {
                    var state = spawner.Customers[i].State;
                    if (state == CustomerState.Entering || state == CustomerState.TicketQueue) tickets = true;
                    else if (state == CustomerState.PopcornQueue) popcorn = true;
                }
                if (tickets && popcorn)
                {
                    var ticketFront = spawner.TicketQueue.Front;
                    var popcornFront = spawner.PopcornQueue.Front;
                    float ticketWait = ticketFront != null && ticketFront.JoinedAt > 0 ? Time.time - ticketFront.JoinedAt : 0;
                    float popcornWait = popcornFront != null && popcornFront.JoinedAt > 0 ? Time.time - popcornFront.JoinedAt : 0;
                    return popcornWait > ticketWait ? "hint.popcorn" : "hint.ticket";
                }
                if (tickets) return "hint.ticket";
                if (popcorn) return "hint.popcorn";
                return start;
            }
            if (game.Flow.Phase == DayPhase.Cleanup)
            {
                bool lightsOn = session == null || session.Lights.On;
                bool dirty = false;
                for (int i = 0; i < Dirt.All.Count; i++)
                    if (Dirt.All[i].InHall) { dirty = true; break; }
                return lightsOn && !dirty ? "" : "hint.clean";
            }
            return "";
        }
    }
}
