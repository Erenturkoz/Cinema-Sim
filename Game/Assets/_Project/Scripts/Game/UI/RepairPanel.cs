using Cinema.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cinema.Game
{
    [RequireComponent(typeof(UIDocument))]
    [DefaultExecutionOrder(20)]
    public class RepairPanel : MonoBehaviour
    {
        private CinemaGame game;
        private Projector projector;
        private RepairGame repair;
        private VisualElement screen, needle;
        private Label progress;
        private int openedFrame;

        public bool IsOpen { get; private set; }
        public int Hits => repair?.Hits ?? 0;

        private void Start()
        {
            game = CinemaGame.Instance;
            screen = GetComponent<UIDocument>().rootVisualElement.Q("repair");
            needle = screen.Q("needle");
            progress = screen.Q<Label>("progress");
            game.EscapePressed += Close;
            Loc.Changed += Refresh;
        }

        private void OnDisable() => Close();

        private void OnDestroy()
        {
            if (game != null) game.EscapePressed -= Close;
            Loc.Changed -= Refresh;
        }

        internal void Open(Projector source)
        {
            if (IsOpen || !isActiveAndEnabled) return;
            projector = source;
            var config = game.Config;
            repair ??= new RepairGame(config, game.Balance.RepairRequiredHits);
            var green = screen.Q("green");
            green.style.left = Length.Percent(config.RepairGreenMin * 100);
            green.style.width = Length.Percent((config.RepairGreenMax - config.RepairGreenMin) * 100);
            needle.style.left = Length.Percent(repair.Needle * 100);
            openedFrame = Time.frameCount;
            IsOpen = true;
            game.LockInput(this);
            screen.RemoveFromClassList("hidden");
            Refresh();
        }

        private void Refresh()
        {
            if (!IsOpen) return;
            screen.Q<Label>("title").text = Loc.T("repair.title");
            screen.Q<Label>("instructions").text = Loc.T("repair.instructions");
            progress.text = Loc.T("repair.progress", Hits, repair.RequiredHits);
        }

        private void Update()
        {
            if (!IsOpen || game.Paused || openedFrame == Time.frameCount) return;
            var map = game.Controls.FindActionMap("Gameplay");
            // Score the needle position the player saw on the last rendered frame.
            if (map["Interact"].WasPressedThisFrame() || map["Use"].WasPressedThisFrame())
            {
                bool hit = repair.Press();
                AudioHub.Instance?.PlayUI(hit ? Sfx.RepairHit : Sfx.RepairMiss);
                if (repair.IsDone) { projector.Repair(); return; }
                progress.text = Loc.T(hit ? "repair.hit" : "repair.miss", Hits, repair.RequiredHits);
                progress.EnableInClassList("miss", !hit);
            }
            repair.Tick(Time.deltaTime);
            needle.style.left = Length.Percent(repair.Needle * 100);
        }

        private void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (game != null) game.UnlockInput(this);
            screen.AddToClassList("hidden");
            progress.RemoveFromClassList("miss");
        }

        internal void ResetRepair()
        {
            Close();
            repair = null;
        }
    }
}
