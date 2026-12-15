using System;
using Cinema.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cinema.Game
{
    /// <summary>The production shop, also used by delivery captures.</summary>
    public sealed class ShopView
    {
        private readonly VisualElement root;
        private readonly VisualElement screen;
        private readonly Career career;
        private readonly GameConfig config;
        public event Action BackClicked;
        public event Action<Upgrade> BuyClicked;
        public event Action<StaffRole> StaffClicked;
        public bool IsVisible => !screen.ClassListContains("hidden");

        public ShopView(VisualElement root, Career career, GameConfig config)
        {
            this.root = root; this.career = career; this.config = config;
            screen = root.Q("shop-screen");
            root.Q<Button>("back").clicked += () => BackClicked?.Invoke();
            foreach (Upgrade upgrade in Enum.GetValues(typeof(Upgrade)))
            {
                var row = Row(upgrade.ToString(), true);
                root.Q("upgrades").Add(row);
                row.Q<Button>().clicked += () => BuyClicked?.Invoke(upgrade);
            }
            foreach (StaffRole role in Enum.GetValues(typeof(StaffRole)))
            {
                var row = Row(role.ToString(), false);
                root.Q("helpers").Add(row);
                row.Q<Button>().clicked += () => StaffClicked?.Invoke(role);
            }
            Refresh();
        }

        private static VisualElement Row(string id, bool upgrade)
        {
            var row = new VisualElement { name = "row-" + id };
            row.AddToClassList("shop-row");
            var copy = new VisualElement(); copy.AddToClassList("shop-copy");
            var title = new Label { name = "name-" + id }; title.AddToClassList("shop-name"); copy.Add(title);
            var effect = new Label { name = "effect-" + id }; effect.AddToClassList("shop-effect"); copy.Add(effect);
            row.Add(copy);
            var amounts = new VisualElement(); amounts.AddToClassList("shop-amounts");
            var price = new Label { name = "price-" + id }; price.AddToClassList("shop-price"); amounts.Add(price);
            var state = new Label { name = "state-" + id }; state.AddToClassList("shop-state"); amounts.Add(state);
            row.Add(amounts);
            var button = new Button { name = (upgrade ? "buy-" : "hire-") + id };
            button.AddToClassList("btn"); button.AddToClassList("shop-action"); row.Add(button);
            return row;
        }

        public void SetVisible(bool visible) => screen.EnableInClassList("hidden", !visible);
        private static string Number(float value) => value.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo(Loc.Language));
        private string Effect(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.FastPopcorn: return Loc.T("shop.effect.FastPopcorn", Number(config.FastPopcornFillSeconds));
                case Upgrade.Sign: return Loc.T("shop.effect.Sign", config.SignBaseCustomers);
                case Upgrade.SturdyProjector: return Loc.T("shop.effect.SturdyProjector", config.SturdyProjectorRepairRequiredHits);
                case Upgrade.ComfySeats: return Loc.T("shop.effect.ComfySeats", Number(config.ComfySeatsStartMood));
                case Upgrade.FifthRow: return Loc.T("shop.effect.FifthRow", config.FifthRowSeats, config.FifthRowBaseCustomers);
                default: throw new ArgumentOutOfRangeException(nameof(upgrade));
            }
        }
        public void Refresh()
        {
            root.Q<Label>("title").text = Loc.T("shop.title");
            root.Q<Label>("cash").text = Loc.T("shop.cash", DayEndView.Money(career.Cash));
            root.Q<Label>("arrival").text = Loc.T("shop.arrival");
            root.Q<Label>("upgrades-title").text = Loc.T("shop.upgrades");
            root.Q<Label>("helpers-title").text = Loc.T("shop.helpers");
            root.Q<Button>("back").text = Loc.T("shop.back");
            foreach (Upgrade upgrade in Enum.GetValues(typeof(Upgrade)))
            {
                string id = upgrade.ToString();
                bool owned = career.Owns(upgrade);
                int missing = career.MissingFor(upgrade);
                root.Q<Label>("name-" + id).text = Loc.T("shop.name." + id);
                root.Q<Label>("effect-" + id).text = Effect(upgrade);
                root.Q<Label>("price-" + id).text = DayEndView.Money(career.PriceOf(upgrade));
                root.Q<Label>("state-" + id).text = owned ? Loc.T("shop.owned")
                    : missing > 0 ? Loc.T("shop.missing", missing) : Loc.T("shop.available");
                var button = root.Q<Button>("buy-" + id);
                button.text = Loc.T(owned ? "shop.owned" : "shop.buy");
                button.SetEnabled(!owned && missing == 0);
            }
            int remaining = career.Cash;
            string absent = "";
            foreach (StaffRole role in Enum.GetValues(typeof(StaffRole)))
            {
                string id = role.ToString(); bool hired = career.IsHired(role);
                root.Q<Label>("name-" + id).text = Loc.T("shop.name." + id);
                root.Q<Label>("effect-" + id).text = Loc.T("shop.effect." + id);
                root.Q<Label>("price-" + id).text = Loc.T("shop.wage", career.WageOf(role));
                root.Q<Label>("state-" + id).text = hired ? Loc.T("shop.tomorrow") : Loc.T("shop.not_hired");
                root.Q<Button>("hire-" + id).text = Loc.T(hired ? "shop.dismiss" : "shop.hire");
                // Same priority as Career.BeginDay: clerk first, cleaner from the remainder.
                if (!hired) continue;
                if (remaining >= career.WageOf(role)) remaining -= career.WageOf(role);
                else absent = absent.Length == 0 ? Loc.T("shop.name." + id)
                    : Loc.T("shop.both", absent, Loc.T("shop.name." + id));
            }
            root.Q<Label>("wage-warning").text = absent.Length == 0 ? Loc.T("shop.wages_ready") : Loc.T("shop.stays_home", absent);
        }
    }

    [RequireComponent(typeof(UIDocument))]
    public sealed class ShopPanel : MonoBehaviour
    {
        private CinemaGame game;
        private DayEndPanel dayEnd;
        public ShopView View { get; private set; }
        public bool IsOpen => View != null && View.IsVisible;
        private void Start()
        {
            game = CinemaGame.Instance;
            dayEnd = FindFirstObjectByType<DayEndPanel>();
            View = new ShopView(GetComponent<UIDocument>().rootVisualElement, game.Career, game.Config);
            View.BackClicked += Back;
            View.BuyClicked += Buy;
            View.StaffClicked += ToggleStaff;
            game.Career.Changed += View.Refresh;
            game.Flow.PhaseChanged += OnPhase;
            game.EscapePressed += Escape;
            Loc.Changed += View.Refresh;
        }
        public void Open()
        {
            if (game.WaitingInMenu || game.Flow.Phase != DayPhase.Summary) return;
            game.LockInput(this);
            dayEnd.HideForShop();
            View.Refresh(); View.SetVisible(true);
        }
        private void Buy(Upgrade upgrade)
        {
            if (IsOpen && !game.Paused && game.Career.TryBuy(upgrade)) AudioHub.Instance?.PlayUI(Sfx.Cash);
        }
        private void ToggleStaff(StaffRole role)
        {
            if (IsOpen && !game.Paused) game.Career.SetHired(role, !game.Career.IsHired(role));
        }
        public void Back()
        {
            if (!IsOpen) return;
            if (game != null && dayEnd != null && game.Flow.Phase == DayPhase.Summary) dayEnd.ShowSummary();
            Close();
        }
        private void Escape()
        {
            if (!IsOpen || game.Paused || game.EscapeConsumed) return;
            game.ConsumeEscape(); Back();
        }
        private void OnPhase(DayPhase phase) { if (phase != DayPhase.Summary) Close(); }
        private void Close() { View?.SetVisible(false); if (game != null) game.UnlockInput(this); }
        private void OnDisable() { if (IsOpen && dayEnd != null) Back(); else Close(); }
        private void OnDestroy()
        {
            if (game != null && View != null)
            {
                game.Career.Changed -= View.Refresh;
                game.Flow.PhaseChanged -= OnPhase;
                game.EscapePressed -= Escape;
            }
            if (View != null) Loc.Changed -= View.Refresh;
        }
    }
}
