using UnityEngine;

namespace Cinema.Game
{
    public class TicketDesk : MonoBehaviour, IInteractable
    {
        private CinemaGame game;
        private bool printing;
        private float readyAt;
        public bool Printed => printing && Time.time >= readyAt;
        private QueueLine Queue => game.Spawner.TicketQueue;

        private void Awake() => game = CinemaGame.Instance;
        public void DiscardPrinted() => printing = false;

        public string PromptKey(Interactor who)
        {
            if (game.Flow.Phase != Cinema.Core.DayPhase.BoxOffice) return "";
            if (!printing) return "prompt.print_ticket";
            if (!Printed) return "";
            return Queue.FrontReady ? "prompt.give_ticket" : "prompt.no_customer";
        }

        public void Interact(Interactor who)
        {
            if (game.Flow.Phase != Cinema.Core.DayPhase.BoxOffice) return;
            if (!printing)
            {
                printing = true;
                AudioHub.Instance?.Play(Sfx.TicketPrint, transform.position);
                readyAt = Time.time + game.Config.TicketPrintSeconds;
                return;
            }
            if (!Printed || !Queue.FrontReady || !Queue.Front.TryGiveTicket()) return;
            printing = false;
            game.Ledger.SellTicket();
            AudioHub.Instance?.Play(Sfx.Cash, transform.position);
        }

        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
