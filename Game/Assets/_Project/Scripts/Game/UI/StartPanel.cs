using Cinema.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cinema.Game
{
    internal static class MenuLanguage
    {
        public static void Bind(VisualElement root)
        {
            root.Q<Button>("lang-tr").clicked += () => Loc.SetLanguage(Loc.Turkish);
            root.Q<Button>("lang-en").clicked += () => Loc.SetLanguage(Loc.English);
        }
        public static void Refresh(VisualElement root)
        {
            root.Q<Label>("l-language").text = Loc.T("pause.language");
            root.Q<Button>("lang-tr").text = Loc.T("pause.lang.tr");
            root.Q<Button>("lang-en").text = Loc.T("pause.lang.en");
            root.Q("lang-tr").EnableInClassList("on", Loc.Language == Loc.Turkish);
            root.Q("lang-en").EnableInClassList("on", Loc.Language == Loc.English);
        }
    }

    public sealed class StartView
    {
        private readonly VisualElement root;
        private readonly VisualElement screen;
        private readonly Career career;
        private readonly LoadResult result;
        public bool Confirming { get; private set; }
        public bool HasSave => result == LoadResult.Ok || result == LoadResult.FromBackup;
        public event System.Action ContinueClicked, NewGameClicked, QuitClicked;
        public StartView(VisualElement root, Career career, LoadResult result)
        {
            this.root = root; this.career = career; this.result = result;
            screen = root.Q("start-screen");
            root.Q<Button>("continue").clicked += () => { if (HasSave) ContinueClicked?.Invoke(); };
            root.Q<Button>("new").clicked += () => { if (HasSave) Confirm(true); else NewGameClicked?.Invoke(); };
            root.Q<Button>("cancel").clicked += () => Confirm(false);
            root.Q<Button>("confirm").clicked += () => { if (Confirming) NewGameClicked?.Invoke(); };
            root.Q<Button>("quit").clicked += () => QuitClicked?.Invoke();
            MenuLanguage.Bind(root);
            Refresh();
        }
        public void SetVisible(bool visible) => screen.EnableInClassList("hidden", !visible);
        public void Confirm(bool value) { Confirming = value; Refresh(); root.Q<Button>(value ? "cancel" : "new").Focus(); }
        public void Refresh()
        {
            root.Q<Label>("title").text = Loc.T("start.title");
            root.Q<Button>("continue").text = Loc.T("start.continue", career.Day, DayEndView.Money(career.Cash));
            root.Q("continue").EnableInClassList("hidden", !HasSave);
            root.Q("continue").EnableInClassList("primary", HasSave);
            root.Q("continue").EnableInClassList("btn-ghost", !HasSave);
            root.Q<Button>("new").text = Loc.T("start.new");
            root.Q("new").EnableInClassList("primary", !HasSave);
            root.Q("new").EnableInClassList("btn-ghost", HasSave);
            root.Q<Label>("loss").text = Loc.T("start.loss", career.Day, DayEndView.Money(career.Cash));
            root.Q<Button>("cancel").text = Loc.T("start.cancel");
            root.Q<Button>("confirm").text = Loc.T("start.confirm");
            root.Q("choices").EnableInClassList("hidden", Confirming);
            root.Q("confirmation").EnableInClassList("hidden", !Confirming);
            root.Q<Button>("quit").text = Loc.T("pause.quit");
            root.Q<Label>("notice").text = result == LoadResult.Unreadable ? Loc.T("start.unreadable")
                : result == LoadResult.FromBackup ? Loc.T("start.backup") : "";
            root.Q("notice").EnableInClassList("hidden", result != LoadResult.Unreadable && result != LoadResult.FromBackup);
            MenuLanguage.Refresh(root);
        }
    }

    [RequireComponent(typeof(UIDocument))]
    public sealed class StartPanel : MonoBehaviour
    {
        private CinemaGame game;
        public StartView View { get; private set; }
        private void Start()
        {
            game = CinemaGame.Instance;
            View = new StartView(GetComponent<UIDocument>().rootVisualElement, game.Career, game.LoadResult);
            View.ContinueClicked += game.ContinueGame;
            View.NewGameClicked += game.NewGame;
            View.QuitClicked += PausePanel.Quit;
            game.GameContinued += Continued;
            game.EscapePressed += Escape;
            Loc.Changed += View.Refresh;
            View.SetVisible(game.WaitingInMenu);
        }
        private void Escape() { if (game.WaitingInMenu && View.Confirming) View.Confirm(false); }
        private void Continued() => View.SetVisible(false);
        private void OnDestroy()
        {
            if (game != null) { game.GameContinued -= Continued; game.EscapePressed -= Escape; }
            if (View != null) Loc.Changed -= View.Refresh;
        }
    }
}
