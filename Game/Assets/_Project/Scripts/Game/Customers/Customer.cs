using Cinema.Core;
using System.Collections;
using UnityEngine;

namespace Cinema.Game
{
    public enum CustomerState { Entering, TicketQueue, PopcornQueue, WaitingDoor, GoingToSeat, Seated, Leaving }

    public class Customer : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform icons;
        [SerializeField] private GameObject ticketIcon;
        [SerializeField] private GameObject popcornIcon;
        [SerializeField] private GameObject angryIcon;
        private GameObject currentIcon;
        private CinemaGame game;
        private CustomerSpawner spawner;
        private Patience patience;
        private bool waitingForSlot;
        private bool dirtyHallChecked;
        private bool ejected;

        public int Id { get; private set; }
        public float SpawnedAt { get; private set; }
        public CustomerState State { get; private set; }
        public CustomerMood Mood { get; private set; }
        public bool HasTicket { get; private set; }
        public bool IsSneaker { get; private set; }
        public bool WantsPopcorn { get; private set; }
        public bool HasPopcorn { get; private set; }
        public Seat Seat { get; private set; }
        private int requestLine;
        private float objectionUntil;
        public string RequestedSeatName => Seat != null && !HasTicket ? Seat.Name : "";
        public bool SeatBubbleVisible => Seat != null && !HasTicket && AtDesk && Mover.Arrived;
        public string SeatRequestText => Loc.T(Time.time < objectionUntil ? "ticket.objection" : "ticket.request." + requestLine, RequestedSeatName);
        internal void EnsureRequestedSeat()
        {
            if (!AtDesk || !Mover.Arrived || Seat != null) return;
            if (spawner.Seats.TryReserve(this, out Seat seat))
            { Seat = seat; requestLine = game.Random.Next(1, 5); }
        }
        internal void WrongSeat()
        {
            Mood.Apply(MoodReason.WrongSeat);
            objectionUntil = Time.time + game.Config.CustomerReactionSeconds;
            GetComponent<CustomerVisual>()?.ObjectToSeat();
        }
        internal void RemovedFromQueue(QueueLine queue)
        {
            if (queue != spawner.TicketQueue || HasTicket) return;
            spawner.Seats.Release(this); Seat = null;
        }
        public float JoinedAt { get; private set; }
        internal CustomerMover Mover { get; private set; }
        /// <summary>True while the angry icon shows, i.e. in a queue past half the patience.</summary>
        public bool IsAngry => currentIcon != null && currentIcon == angryIcon;

        internal void Initialize(CustomerSpawner owner, int id, bool wantsPopcorn, bool sneaker = false)
        {
            spawner = owner;
            game = CinemaGame.Instance;
            Id = id;
            SpawnedAt = Time.time;
            WantsPopcorn = wantsPopcorn;
            Mood = new CustomerMood(game.Config, game.Balance.StartMood);
            Mover = GetComponent<CustomerMover>();
            var look = GetComponent<CustomerVisual>();
            if (look != null) look.Initialize(game.Random);
            if (sneaker)
            {
                if (!owner.Seats.TryReserve(this, out Seat seat)) { Destroy(gameObject); return; }
                Seat = seat;
                IsSneaker = true;
                gameObject.AddComponent<Sneaker>();
                Mover.SetSneaking(true);
                WaitInFoyer();
                return;
            }
            var slots = owner.Layout.TicketQueue;
            Mover.MoveTo(slots[slots.Length - 1].position);
            Show(ticketIcon);
        }

        private void Update()
        {
            if (spawner == null || game.Paused) return;
            switch (State)
            {
                case CustomerState.Entering:
                    if (!waitingForSlot && (Mover.Arrived || spawner.TicketQueue.Full))
                        waitingForSlot = !spawner.TicketQueue.TryJoin(this);
                    break;
                case CustomerState.TicketQueue:
                    EnsureRequestedSeat();
                    if (Expired()) TryGiveTicket();
                    break;
                case CustomerState.PopcornQueue:
                    if (waitingForSlot) break;
                    if (patience == null)
                    {
                        if (!Mover.Arrived) break;
                        StartPatience();
                    }
                    if (Expired()) WaitInFoyer();
                    break;
                case CustomerState.GoingToSeat:
                    if (!Mover.Arrived) break;
                    Mover.Sit(Seat);
                    Seat.Occupied = true;
                    State = CustomerState.Seated;
                    if (IsSneaker) spawner.SneakerSat();
                    else if (!dirtyHallChecked)
                    {
                        dirtyHallChecked = true;
                        foreach (var dirt in Dirt.All)
                            if (dirt.InHall) { Mood.Apply(MoodReason.DirtyHall); break; }
                    }
                    break;
                case CustomerState.Leaving:
                    if (Mover.Arrived) Destroy(gameObject);
                    break;
            }
        }

        internal void TakeSlot(QueueLine queue, Vector3 position)
        {
            waitingForSlot = false;
            if (queue == spawner.TicketQueue)
            {
                State = CustomerState.TicketQueue;
                StartPatience();
            }
            Mover.MoveTo(position);
        }

        private void StartPatience()
        {
            JoinedAt = Time.time;
            patience = new Patience(game.Config.PatienceSeconds);
        }

        // Both the interaction and Update observe the same scaled clock, regardless of script order.
        private bool Expired()
        {
            patience.Tick(Time.time - JoinedAt - patience.Elapsed);
            if (patience.IsAngry) Show(angryIcon);
            return patience.IsExpired;
        }

        public bool TryGiveTicket()
        {
            if (game.Flow.Phase != DayPhase.BoxOffice) return false;
            if (State != CustomerState.TicketQueue) return false;
            if (Expired())
            {
                Mood.ForceOneStar(MoodReason.QueueTooLong);
                Leave(true);
                return false;
            }
            if (spawner.TicketQueue.Front != this || !Mover.Arrived ||
                !spawner.Seats.TryReserve(this, out Seat seat)) return false;

            if (spawner.Seats.Sales.TrySell(Id, spawner.Seats.IndexOf(seat)) != TicketSaleResult.Sold) return false;
            Seat = seat;
            HasTicket = true;
            GetComponent<CustomerVisual>()?.Take();
            if (patience.Elapsed <= game.Config.FastTicketSeconds) Mood.Apply(MoodReason.FastTicket);
            spawner.TicketQueue.Remove(this);
            if (WantsPopcorn)
            {
                State = CustomerState.PopcornQueue;
                Show(popcornIcon);
                patience = null;
                JoinedAt = 0;
                waitingForSlot = !spawner.PopcornQueue.TryJoin(this);
            }
            else WaitInFoyer();
            return true;
        }

        private void WaitInFoyer()
        {
            if (State == CustomerState.PopcornQueue)
            {
                spawner.PopcornQueue.Remove(this);
                if (!HasPopcorn) Mood.Apply(MoodReason.NoPopcorn);
            }
            State = CustomerState.WaitingDoor;
            Show(null);
            if (FilmSession.Instance != null && FilmSession.Instance.Door.IsOpen)
            {
                EnterHall();
                return;
            }
            int index = System.Array.IndexOf(spawner.Layout.Seats, Seat);
            Mover.MoveTo(spawner.Layout.FoyerSpots[index].position);
        }

        public bool TryGivePopcorn()
        {
            if (game.Flow.Phase != DayPhase.BoxOffice || State != CustomerState.PopcornQueue) return false;
            if (patience != null && Expired()) { WaitInFoyer(); return false; }
            if (spawner.PopcornQueue.Front != this || !Mover.Arrived || waitingForSlot) return false;
            HasPopcorn = true;
            GetComponent<CustomerVisual>()?.Take();
            Mood.Apply(MoodReason.GotPopcorn);
            WaitInFoyer();
            return true;
        }

        public void SkipPopcorn()
        {
            if (State == CustomerState.PopcornQueue) WaitInFoyer();
        }

        public void EnterHall()
        {
            if (State != CustomerState.WaitingDoor) return;
            State = CustomerState.GoingToSeat;
            Mover.MoveTo(Seat.StandPoint.position);
        }

        internal bool AcceptDoorTicket()
        {
            if (!IsSneaker || State != CustomerState.GoingToSeat) return false;
            if (spawner.Seats.Sales.TrySell(Id, spawner.Seats.IndexOf(Seat)) != TicketSaleResult.Sold) return false;
            IsSneaker = false;
            HasTicket = true;
            Mover.SetSneaking(false);
            game.Ledger.SellTicket();
            GetComponent<CustomerVisual>()?.Take();
            CashDrawer.NotifySale();
            AudioHub.Instance?.Play(Sfx.Cash, transform.position);
            return true;
        }

        public void Leave(bool writeReview)
        {
            if (State == CustomerState.Leaving) return;
            if (IsSneaker)
            {
                spawner.SneakerLeft();
                Mover.SetSneaking(false);
            }
            else if (CanModerate) FilmSession.Instance.Problems.Departing(this);
            Seat occupiedSeat = State == CustomerState.Seated ? Seat : null;
            if (State == CustomerState.TicketQueue || State == CustomerState.Entering) spawner.TicketQueue.Remove(this);
            if (State == CustomerState.PopcornQueue) spawner.PopcornQueue.Remove(this);
            spawner.Seats.Release(this);
            Seat = null;
            State = CustomerState.Leaving;
            Show(null);
            if (writeReview && !IsSneaker) game.Review.Add(Id, Mood.Stars, Mood.StrongestReason);
            if (occupiedSeat != null) StartCoroutine(StandAndLeave(occupiedSeat));
            else Mover.MoveTo(spawner.Layout.Exit.position);
        }

        private IEnumerator StandAndLeave(Seat occupiedSeat)
        {
            // Spreads out the crowd after a film; an ejected customer gets up at once in any phase.
            float delay = ejected || game.Flow.Phase == DayPhase.Film ? 0 : (float)game.Random.NextDouble() * game.Config.CustomerStandDelayMaxSeconds;
            if (!ejected && game.Flow.Phase == DayPhase.Cleanup && !HasPopcorn && Mood.Value >= game.Config.ApplauseMoodThreshold)
                GetComponent<CustomerVisual>()?.React("ClapSit");
            if (delay > 0) yield return new WaitForSeconds(delay);
            var look = GetComponent<CustomerVisual>();
            Mover.Stand(occupiedSeat, look != null ? look.StandUpSeconds : 0);
            Mover.MoveTo(spawner.Layout.Exit.position);
        }

        private void OnDestroy()
        {
            if (spawner != null)
            {
                spawner.TicketQueue.Remove(this); spawner.PopcornQueue.Remove(this);
                spawner.Seats.Release(this); spawner.Forget(this);
            }
        }

        private void Show(GameObject icon)
        {
            if (currentIcon == icon) return;
            if (currentIcon != null) currentIcon.SetActive(false);
            currentIcon = icon;
            if (icon != null) icon.SetActive(true);
        }

        private void LateUpdate()
        {
            if (currentIcon != null)
            { currentIcon.SetActive(!SeatBubbleVisible); icons.rotation = spawner.View.rotation; }
        }

        private bool AtDesk => State == CustomerState.TicketQueue && spawner.TicketQueue.Front == this;
        private bool AtPopcorn => State == CustomerState.PopcornQueue && spawner.PopcornQueue.Front == this;
        private bool CanModerate => State == CustomerState.Seated && game.Flow.Phase == DayPhase.Film;
        private bool CanEject => CanModerate || (IsSneaker && State == CustomerState.Seated);

        public void Warn()
        {
            if (CanModerate) FilmSession.Instance.Problems.Warn(this);
        }

        public void Eject()
        {
            if (!CanEject) return;
            if (IsSneaker) game.ShowMessage("msg.sneaker_caught");
            else FilmSession.Instance.Problems.Eject(this);
            ejected = true;
            Leave(true);
        }

        public string PromptKey(Interactor who)
        {
            if (IsSneaker && State == CustomerState.GoingToSeat) return "prompt.sell_at_door";
            if (CanModerate) return "prompt.warn";
            if (AtDesk) return spawner.Desk.PromptKey(who);
            if (!AtPopcorn) return "";
            string key = FilmSession.Instance.Machine.PromptKey(who);
            bool noBucket = who.Hand.Current == null || who.Hand.Current.GetComponent<Bucket>() == null;
            if (key.Length == 0 && noBucket && game.Flow.Phase == DayPhase.BoxOffice && spawner.PopcornQueue.FrontReady)
                return "prompt.need_bucket";
            return key;
        }
        public void Interact(Interactor who)
        {
            if (IsSneaker && State == CustomerState.GoingToSeat) GetComponent<Sneaker>().SellTicketAtDoor();
            else if (CanModerate) Warn();
            else if (AtDesk) spawner.Desk.Interact(who);
            else if (AtPopcorn) FilmSession.Instance.Machine.Interact(who);
        }
        public string AltPromptKey(Interactor who) => CanEject ? "prompt.eject" : "";
        public void AltInteract(Interactor who) => Eject();
    }
}
