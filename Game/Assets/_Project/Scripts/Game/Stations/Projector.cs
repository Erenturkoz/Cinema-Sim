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
        public void Break() { IsBroken = true; screen.SetBroken(true); }
        public string PromptKey(Interactor who) => CinemaGame.Instance.Flow.Phase == DayPhase.BoxOffice ? "prompt.start_film" : "";
        public void Interact(Interactor who) => TryStart();
        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
