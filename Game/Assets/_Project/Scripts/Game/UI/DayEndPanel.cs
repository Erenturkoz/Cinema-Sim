using Cinema.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cinema.Game
{
    /// <summary>Draws DayEndRecord into DayEnd.uxml.</summary>
    public class DayEndView
    {
        private readonly VisualElement root;
        private readonly VisualElement screen;
        private DayEndRecord last;
        private int filledStars;

        public event System.Action NextDayClicked;
        public event System.Action ShopClicked;

        public DayEndView(VisualElement root, GameConfig config)
        {
            this.root = root;
            screen = root.Q("dayend");
            this.config = config;
            var comments = root.Q("comments");
            comments.Clear();
            for (int i = 0; i < Mathf.Max(1, config.DayEndComments); i++)
            {
                var label = new Label { name = "comment-" + i };
                label.AddToClassList("comment");
                comments.Add(label);
            }
            root.Q<Button>("next").clicked += () => NextDayClicked?.Invoke();
            root.Q<Button>("shop").clicked += () => ShopClicked?.Invoke();
            root.Q("stars").generateVisualContent += mgc => UiDraw.Stars(mgc, mgc.visualElement.contentRect, filledStars);
        }

        private readonly GameConfig config;

        public bool IsVisible => !screen.ClassListContains("hidden");
        public void SetVisible(bool visible) => screen.EnableInClassList("hidden", !visible);
        public void SetCash(int cash) => root.Q<Label>("cash").text = Loc.T("shop.cash", Money(cash));

        public static string Money(int value) => value < 0 ? "-" + (-value) + " $" : value + " $";

        /// <summary>One decimal with the language's separator, like 3,9 or 3.9.</summary>
        public static string Score(float average) =>
            (Mathf.Round(average * 10f) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                .Replace('.', Loc.Language == Loc.Turkish ? ',' : '.');

        public void Apply(DayEndRecord data)
        {
            last = data;
            root.Q<Label>("title").text = Loc.T("day.title", data.Day);
            root.Q<Label>("l-tickets").text = Loc.T("day.tickets");
            root.Q<Label>("v-tickets").text = Money(data.TicketIncome);
            root.Q<Label>("l-popcorn").text = Loc.T("day.popcorn");
            root.Q<Label>("v-popcorn").text = Money(data.PopcornIncome);
            root.Q<Label>("l-expenses").text = Loc.T("day.expenses");
            root.Q<Label>("v-expenses").text = Money(-(data.Expenses - data.Wages - data.NightCleaning));
            root.Q("row-wages").EnableInClassList("hidden", data.Wages == 0);
            root.Q("row-cleaning").EnableInClassList("hidden", data.NightCleaning == 0);
            root.Q<Label>("l-wages").text = Loc.T("day.wages");
            root.Q<Label>("v-wages").text = Money(-data.Wages);
            root.Q<Label>("l-cleaning").text = Loc.T("day.cleaning");
            root.Q<Label>("v-cleaning").text = Money(-data.NightCleaning);
            root.Q<Label>("l-profit").text = Loc.T("day.profit");
            root.Q<Label>("v-profit").text = Money(data.Profit);
            root.Q("row-profit").EnableInClassList("loss", data.Profit < 0);
            root.Q("row-sneakers").EnableInClassList("hidden", data.Sneakers == 0);
            root.Q<Label>("l-sneakers").text = Loc.T("dayend.sneakers");
            root.Q<Label>("v-sneakers").text = data.Sneakers.ToString();
            root.Q<Label>("l-score").text = Loc.T("day.score");
            root.Q<Label>("v-score").text = Score(data.Average);
            filledStars = Mathf.Clamp(Mathf.RoundToInt(data.Average), 0, config.MaximumStars);
            root.Q("stars").MarkDirtyRepaint();
            root.Q<Label>("comments-title").text = Loc.T("day.comments");
            for (int i = 0; i < Mathf.Max(1, config.DayEndComments); i++)
            {
                var label = root.Q<Label>("comment-" + i);
                bool has = i < data.CommentKeys.Length;
                label.EnableInClassList("hidden", !has && !(i == 0));
                if (has) label.text = "\u201C" + Loc.T(data.CommentKeys[i]) + "\u201D";
                else if (i == 0) label.text = Loc.T("day.no_comments");
            }
            root.Q<Button>("next").text = Loc.T("day.next");
            root.Q<Button>("shop").text = Loc.T("shop.title");
        }

        public void Refresh() { if (last != null) Apply(last); }
    }

    /// <summary>Opens at the end of the day, holds the input lock and starts the next day.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class DayEndPanel : MonoBehaviour
    {
        private DayEndView view;
        private CinemaGame game;

        public DayEndView View => view;
        public bool IsOpen => view != null && view.IsVisible;

        private void Start()
        {
            game = CinemaGame.Instance;
            view = new DayEndView(GetComponent<UIDocument>().rootVisualElement, game.Config);
            view.NextDayClicked += NextDay;
            view.ShopClicked += () => FindFirstObjectByType<ShopPanel>().Open();
            game.Flow.PhaseChanged += OnPhaseChanged;
            Loc.Changed += OnLanguageChanged;
            game.GameContinued += OnGameContinued;
            OnGameContinued();
        }

        private void OnDestroy()
        {
            if (game != null)
            {
                game.Flow.PhaseChanged -= OnPhaseChanged;
                game.GameContinued -= OnGameContinued;
                game.UnlockInput(this);
            }
            Loc.Changed -= OnLanguageChanged;
        }

        private void OnGameContinued()
        { if (!game.WaitingInMenu && game.Flow.Phase == DayPhase.Summary) Open(); }

        private void OnLanguageChanged() { view?.Refresh(); view?.SetCash(game.Career.Cash); }

        private void OnPhaseChanged(DayPhase phase)
        {
            if (phase == DayPhase.Summary) Open();
            else Close();
        }

        public void ShowSummary() => Open();
        public void HideForShop() => Close();

        private void Open()
        {
            if (game.WaitingInMenu) return;
            view.Apply(game.DayEndRecord);
            view.SetCash(game.Career.Cash);
            view.SetVisible(true);
            game.LockInput(this);
        }

        private void Close()
        {
            view.SetVisible(false);
            game.UnlockInput(this);
        }

        private void OnDisable() { if (view != null) Close(); }

        private void NextDay()
        {
            if (game.Flow.Phase == DayPhase.Summary) game.Flow.StartNextDay();
        }
    }
}
