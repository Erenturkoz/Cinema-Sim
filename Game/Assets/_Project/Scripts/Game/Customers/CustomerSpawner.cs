using System;
using System.Collections.Generic;
using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    public class CustomerSpawner : MonoBehaviour
    {
        [SerializeField] private TicketDesk desk;
        [SerializeField] private Transform view;
        private readonly List<Customer> customers = new List<Customer>();
        private CinemaGame game;
        private int nextId;
        private int spawned;
        private int popcornLeft;
        private float started;
        private float[] arrivals;
        private float lastSpawnAt = float.NegativeInfinity;
        private int lastSpawnFrame = -1;
        private bool pendingSneaker;
        private bool checkedDoor;
        private bool hintShown;
        private float hintUntil;

        internal bool ShowSneakerHint => Time.time < hintUntil;
        internal void SneakerLeft() => hintUntil = 0;

        internal void SneakerSat()
        {
            if (hintShown) return;
            hintShown = true;
            if (!game.MarkHintSeen("hint.sneaker")) return;
            hintUntil = Time.time + game.Config.SneakerHintSeconds;
        }

        public TicketDesk Desk => desk;
        public Transform View => view;
        public SceneLayout Layout { get; private set; }
        public SeatMap Seats { get; private set; }
        public QueueLine TicketQueue { get; private set; }
        public QueueLine PopcornQueue { get; private set; }
        public IReadOnlyList<Customer> Customers => customers;
        public int SessionCount { get; private set; }
        public int RemainingToSpawn => SessionCount - spawned;

        private void Awake()
        {
            game = CinemaGame.Instance;
            Layout = GetComponent<SceneLayout>();
            Seats = GetComponent<SeatMap>();
            TicketQueue = new QueueLine(Layout.TicketQueue);
            PopcornQueue = new QueueLine(Layout.PopcornQueue);
        }

        internal void ClearDepartures()
        {
            // A phase jump or blocked exit must not carry departing customers into the next session.
            // Real removal bypasses animation; normal film-end Leave always stands up.
            foreach (var customer in customers.ToArray())
            {
                if (customer.State != CustomerState.Leaving) continue;
                customers.Remove(customer);
                customer.gameObject.SetActive(false);
                Destroy(customer.gameObject);
            }
        }

        public void BeginSession(int count)
        {
            ClearDepartures();
            checkedDoor = false;
            pendingSneaker = false;
            hintUntil = 0;
            SessionCount = count;
            spawned = 0;
            started = Time.time;
            arrivals = ArrivalSchedule.Create(count, game.Flow.Day == 1 && game.Flow.Session == 0, game.Random, game.Config);
            popcornLeft = (int)Math.Round(count * game.Config.PopcornShare, MidpointRounding.AwayFromZero);
            SpawnDue();
        }

        private void Update()
        {
            if (game.Flow.Phase == DayPhase.BoxOffice && !game.Paused && !game.WaitingInMenu) SpawnDue();
        }

        private void SpawnDue()
        {
            if (Time.frameCount == lastSpawnFrame || Time.time - lastSpawnAt < game.Config.ArrivalMinimumSeconds) return;
            if (spawned < SessionCount && Time.time - started >= arrivals[spawned])
            {
                bool wants = game.Random.Next(SessionCount - spawned) < popcornLeft;
                if (wants) popcornLeft--;
                Spawn(wants, false);
                spawned++;
            }
            else if (pendingSneaker)
            {
                pendingSneaker = false;
                Spawn(false, true);
            }
        }

        internal void DoorOpened()
        {
            var flow = game.Flow;
            if (checkedDoor || flow.Phase != DayPhase.BoxOffice) return;
            checkedDoor = true;
            int expected = RemainingToSpawn;
            foreach (var c in customers)
                if (c.State == CustomerState.Entering || c.State == CustomerState.TicketQueue) expected++;
            int taken = Layout.ActiveSeats.Length - Seats.FreeCount();
            int free = Math.Min(Layout.ActiveSeats.Length, game.Balance.Seats) - taken;
            if (Demand.AllowSneaker(flow.Day, flow.Session, free, expected, game.Random.NextDouble, game.Config))
            {
                pendingSneaker = true;
                SpawnDue();
            }
        }

        private void Spawn(bool wantsPopcorn, bool sneaker)
        {
            lastSpawnAt = Time.time;
            lastSpawnFrame = Time.frameCount;
            var entrance = Layout.Entrance;
            var root = Instantiate(Layout.CustomerPrefab, entrance.position, entrance.rotation, null);
            var customer = root.GetComponent<Customer>();
            customers.Add(customer);
            customer.Initialize(this, ++nextId, wantsPopcorn, sneaker);
        }

        internal void Forget(Customer customer) => customers.Remove(customer);
    }
}
