using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    public class Projector : MonoBehaviour, IInteractable
    {
        [SerializeField] private HallDoor door;
        [SerializeField] private FilmScreen screen;
        public bool IsBroken { get; private set; }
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
            IsBroken = broken;
            screen.SetBroken(broken);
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
            return who != null && who.Hand.Held == ToolType.RepairKit ? "prompt.repair" : "prompt.need_repair_kit";
        }

        public void Interact(Interactor who)
        {
            if (PromptKey(who) == "prompt.repair") FilmSession.Instance.Problems.Panel.Open(this);
            else TryStart();
        }
        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
