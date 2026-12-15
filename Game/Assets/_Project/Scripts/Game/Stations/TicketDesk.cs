using UnityEngine;

namespace Cinema.Game
{
    public class TicketDesk : MonoBehaviour, IInteractable
    {
        private const float TicketHiddenY = 1.10f, TicketShownY = 1.215f, TicketSlideSeconds = .3f;
        [SerializeField] private Transform ticket;
        private float shownAt = -1;
        private CinemaGame game;
        private bool printing;
        private float readyAt;
        public bool Printed => printing && Time.time >= readyAt;
        private QueueLine Queue => game.Spawner.TicketQueue;

        private void Awake()
        {
            game = CinemaGame.Instance;
            if (ticket != null) ticket.gameObject.SetActive(false);
        }

        // The model's ticket shows only while the printed ticket waits, sliding out of the printer.
        private void Update()
        {
            if (ticket == null) return;
            bool show = Printed;
            if (ticket.gameObject.activeSelf != show)
            {
                ticket.gameObject.SetActive(show);
                shownAt = Time.time;
            }
            if (!show) return;
            float t = Mathf.Clamp01((Time.time - shownAt) / TicketSlideSeconds);
            Vector3 p = ticket.localPosition;
            p.y = Mathf.Lerp(TicketHiddenY, TicketShownY, t * t * (3 - 2 * t));
            ticket.localPosition = p;
        }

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
            CashDrawer.NotifySale();
            who?.Hand.GetComponent<PlayerArms>()?.Interact();
            AudioHub.Instance?.Play(Sfx.Cash, transform.position);
        }

        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
