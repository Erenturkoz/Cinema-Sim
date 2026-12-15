using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    public class Projector : MonoBehaviour, IInteractable
    {
        [SerializeField] private HallDoor door;
        [SerializeField] private FilmScreen screen;
        [SerializeField] private Transform[] reels;
        public bool IsBroken { get; private set; }
        private AudioHub.LoopHandle hum;

        private void Update()
        {
            // The reels turn while a film runs and stand still when the projector is broken or the game is paused.
            var game = CinemaGame.Instance;
            if (reels == null || IsBroken || game.Paused || game.Flow.Phase != DayPhase.Film) return;
            float step = game.Config.ProjectorReelDegreesPerSecond * Time.deltaTime;
            foreach (Transform reel in reels) reel.Rotate(step, 0, 0, Space.Self);
        }
        public bool ReelsTurning => reels != null && reels.Length > 0 && !IsBroken && CinemaGame.Instance.Flow.Phase == DayPhase.Film;
        public Transform[] Reels => reels;

        private void Start() => CinemaGame.Instance.Flow.PhaseChanged += PhaseChanged;
        private void PhaseChanged(DayPhase phase) => RefreshHum();
        private void RefreshHum()
        {
            hum?.Stop();
            hum = null;
            if (!IsBroken && CinemaGame.Instance.Flow.Phase == DayPhase.Film)
                hum = AudioHub.Instance?.Loop(Sfx.ProjectorHum, transform);
        }
        private void OnDestroy()
        {
            if (CinemaGame.Instance != null) CinemaGame.Instance.Flow.PhaseChanged -= PhaseChanged;
            hum?.Stop();
        }
        public bool TryStart()
        {
            var game = CinemaGame.Instance;
            if (game.Flow.Phase != DayPhase.BoxOffice) return false;
            if (!door.IsOpen)
            {
                game.ShowMessage("msg.open_door_first");
                return false;
            }
            return game.Flow.TryStartFilm();
        }
        public void Break() => FilmSession.Instance.Problems.Start(ProblemType.Projector);

        internal void SetBroken(bool broken)
        {
            if (broken && !IsBroken) AudioHub.Instance?.Play(Sfx.ProjectorBreak, transform.position);
            IsBroken = broken;
            screen.SetBroken(broken);
            RefreshHum();
        }

        public void Repair()
        {
            FilmSession.Instance.Problems.Solve(ProblemType.Projector, this);
        }

        public string PromptKey(Interactor who)
        {
            var phase = CinemaGame.Instance.Flow.Phase;
            if (phase == DayPhase.BoxOffice) return "prompt.start_film";
            if (phase != DayPhase.Film || !IsBroken) return "";
            return CanRepair(who) ? "prompt.repair" : "prompt.need_repair_kit";
        }

        public bool CanRepair(Interactor who) => CinemaGame.Instance.Flow.Phase == DayPhase.Film && IsBroken
            && who != null && who.Hand.Held == ToolType.RepairKit;

        public void Interact(Interactor who)
        {
            if (CanRepair(who)) FilmSession.Instance.Problems.Panel.Open(this);
            else TryStart();
        }
        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
