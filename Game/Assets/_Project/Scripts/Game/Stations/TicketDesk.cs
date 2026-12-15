using Cinema.Core;
using UnityEngine;
namespace Cinema.Game
{
    public class TicketDesk : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform ticket;
        private CinemaGame game;
        private Customer printingFor;
        private Seat printingSeat;
        private float startedAt, readyAt;
        public bool PlayerServing { get; internal set; }
        internal event System.Action PlayerTookOver;
        internal void OpenScreen()
        {
            PlayerServing = true;
            PlayerTookOver?.Invoke();
        }
        public bool IsPrinting => printingFor != null;
        public bool Printed => IsPrinting && Time.time >= readyAt;
        private QueueLine Queue => game.Spawner.TicketQueue;
        private void Awake()
        {
            game = CinemaGame.Instance;
            if (ticket != null) ticket.gameObject.SetActive(false);
        }
        public TicketSaleResult TrySell(Seat seat)
        {
            if (IsPrinting) return TicketSaleResult.Busy;
            if (game.Flow.Phase != DayPhase.BoxOffice || game.Paused) return TicketSaleResult.NoCustomer;
            Customer customer = Queue.FrontReady ? Queue.Front : null;
            customer?.EnsureRequestedSeat();
            var result = game.Spawner.Seats.Sales.Assess(customer != null ? customer.Id : 0, game.Spawner.Seats.IndexOf(seat));
            if (result == TicketSaleResult.WrongSeat) customer.WrongSeat();
            if (result != TicketSaleResult.Sold) return result;
            printingFor = customer; printingSeat = seat;
            startedAt = Time.time; readyAt = startedAt + game.Config.TicketPrintSeconds;
            AudioHub.Instance?.Play(Sfx.TicketPrint, transform.position);
            return result;
        }
        private void Update()
        {
            if (!IsPrinting) return;
            if (game.Flow.Phase != DayPhase.BoxOffice || Queue.Front != printingFor ||
                printingFor.State != CustomerState.TicketQueue || printingFor.Seat != printingSeat)
            { DiscardPrinted(); return; }
            float slide = game.Config.TicketSlideSeconds;
            float t = Mathf.Clamp01((Time.time - Mathf.Max(startedAt, readyAt - slide)) / Mathf.Max(.001f, Mathf.Min(slide, game.Config.TicketPrintSeconds)));
            if (ticket != null)
            {
                ticket.gameObject.SetActive(t > 0);
                Vector3 p = ticket.localPosition; p.y = Mathf.Lerp(1.10f, 1.215f, Mathf.SmoothStep(0, 1, t)); ticket.localPosition = p;
            }
            if (Time.time < readyAt) return;
            Customer customer = printingFor;
            DiscardPrinted();
            if (!customer.TryGiveTicket()) return;
            game.Ledger.SellTicket(); CashDrawer.NotifySale();
            AudioHub.Instance?.Play(Sfx.Cash, transform.position);
        }
        public void DiscardPrinted()
        {
            printingFor = null; printingSeat = null;
            if (ticket != null) ticket.gameObject.SetActive(false);
        }
        public string PromptKey(Interactor who) => game.Flow.Phase == DayPhase.BoxOffice ? "prompt.ticket_screen" : "";
        public void Interact(Interactor who)
        {
            if (game.Flow.Phase == DayPhase.BoxOffice) FindFirstObjectByType<TicketPanel>()?.Open(this);
        }
        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
