using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cinema.Core;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Cinema.Tests.PlayMode
{
    public class CustomerTests : PlayTestBase
    {
        private CinemaGame game;
        private CustomerSpawner spawner;
        private TicketDesk desk;
        private Customer Front => spawner.TicketQueue.Front;

        [TearDown]
        public override void TearDown()
        {
            Time.timeScale = 1;
            base.TearDown();
        }

        private IEnumerator Open(int count = 1, float share = 0, float patience = 40)
        {
            void Configure(Scene scene, LoadSceneMode mode)
            {
                game = CinemaGame.Instance;
                game.Seed = 17;
                game.Config.BaseCustomers = new[] { count };
                game.Config.PopcornShare = share;
                game.Config.PatienceSeconds = patience;
                if (count > 1) game.Config.SpawnWindowSeconds = 2;
            }

            SceneManager.sceneLoaded += Configure;
            try { yield return LoadCinema(); }
            finally { SceneManager.sceneLoaded -= Configure; }
            spawner = game.Spawner;
            desk = spawner.Desk;
            Time.timeScale = 5;
        }

        private IEnumerator Ready()
        {
            yield return WaitUntil(() => spawner.TicketQueue.FrontReady, 30, "customer at slot zero");
        }

        private IEnumerator Print()
        {
            Assert.AreEqual("prompt.print_ticket", desk.PromptKey(null));
            desk.Interact(null);
            desk.Interact(null);
            Assert.IsFalse(desk.Printed);
            yield return WaitUntil(() => desk.Printed, 5, "printed ticket");
        }

        [UnityTest]
        public IEnumerator TicketSold_AddsTenAndReservesSeat()
        {
            yield return Open();
            yield return Print();
            Assert.AreEqual("prompt.no_customer", desk.PromptKey(null));
            desk.Interact(null);
            Assert.IsTrue(desk.Printed);
            yield return Ready();
            var customer = Front;
            Assert.AreEqual("prompt.give_ticket", customer.PromptKey(null));
            var player = spawner.View.GetComponentInParent<PlayerController>();
            player.LookAt(customer.transform.position + Vector3.up * 1.2f);
            yield return null;
            Press(keyboard.eKey);
            yield return null;
            yield return null;
            Release(keyboard.eKey);
            Assert.AreEqual(10, game.Ledger.TicketIncome);
            Assert.IsTrue(customer.HasTicket);
            Assert.IsFalse(customer.TryGiveTicket());
            Assert.AreEqual(CustomerState.WaitingDoor, customer.State);
            var seat = customer.Seat;
            Assert.IsFalse(seat.Occupied);
            Assert.IsFalse(spawner.Seats.Seated.Any());
            customer.EnterHall();
            yield return WaitUntil(() => seat.Occupied, 45, "customer sits");
            Assert.AreSame(customer, spawner.Seats.Near(seat.SitPoint.position, 1).Single());
            customer.Leave(true);
            customer.Leave(true);
            Assert.AreEqual(1, game.Review.Count);
            Assert.IsFalse(seat.Occupied);
            Assert.IsFalse(spawner.Seats.Seated.Any());
            yield return WaitUntil(() => customer == null, 45, "customer reaches exit");
        }

        [UnityTest]
        public IEnumerator TicketWithin15Seconds_AddsFastTicketMood()
        {
            yield return Open();
            yield return Ready();
            var customer = Front;
            yield return Print();
            desk.Interact(null);
            Assert.AreEqual(80, customer.Mood.Value);
            Assert.AreEqual(MoodReason.FastTicket, customer.Mood.StrongestReason);
        }

        [UnityTest]
        public IEnumerator PatienceExpired_LeavesWithOneStarQueueTooLong()
        {
            yield return Open();
            yield return Ready();
            var customer = Front;
            yield return WaitUntil(() => customer.State == CustomerState.Leaving, 30, "queue expiry");
            Assert.IsFalse(customer.TryGiveTicket());
            Assert.AreEqual(1, game.Review.Count);
            Assert.AreEqual(1, game.Review.Average);
            Assert.AreEqual(MoodReason.QueueTooLong, game.Review.PickComments(1, game.Random)[0].reason);
            Assert.AreEqual(0, game.Ledger.TicketIncome);
        }

        [UnityTest]
        public IEnumerator TicketAtSameFrameAsExpiry_NeverBothSellsAndLeaves()
        {
            yield return Open();
            yield return Ready();
            var customer = Front;
            yield return Print();
            // Force the desk to resolve expiry first, before the customer's next Update.
            customer.enabled = false;
            yield return WaitUntil(() => Time.time - customer.JoinedAt >= game.Config.PatienceSeconds,
                30, "first frame at patience limit");
            desk.Interact(null);
            customer.enabled = true;
            int sales = game.Ledger.TicketIncome / game.Config.TicketPrice;
            int departures = customer.State == CustomerState.Leaving ? 1 : 0;
            Assert.AreEqual(1, sales + departures);
            Assert.AreEqual(sales == 1, customer.HasTicket);
            Assert.AreEqual(departures, game.Review.Count);
            Assert.AreEqual(departures == 1, desk.Printed);
        }

        [UnityTest]
        public IEnumerator BlockedCustomer_Recovers()
        {
            yield return Open();
            var customer = spawner.Customers[0];
            var mover = customer.GetComponent<CustomerMover>();
            customer.GetComponent<NavMeshAgent>().speed = 0;
            Vector3 goal = spawner.Layout.TicketQueue[0].position;
            customer.enabled = false;
            Assert.IsTrue(mover.MoveTo(goal));
            float start = Time.time;
            yield return WaitUntil(() => mover.Repathed, 10, "repath");
            Assert.That(Time.time - start, Is.InRange(4.6f, 5.5f));
            Assert.IsFalse(mover.Arrived);
            yield return WaitUntil(() => mover.Arrived, 10, "warp");
            Assert.That(Time.time - start, Is.InRange(9.6f, 10.5f));
            Assert.Less(Vector3.Distance(customer.transform.position, goal), .35f);
        }

        [UnityTest]
        public IEnumerator TwentyFourCustomers_AllGetDistinctSeats()
        {
            yield return Open(24, .5f, 600);
            yield return WaitUntil(() => spawner.TicketQueue.Count == 8 && spawner.TicketQueue.WaitingCount == 16,
                45, "full line and overflow");
            Assert.AreEqual(16, spawner.Customers.Count(c => c.State == CustomerState.Entering));
            Assert.AreEqual(12, spawner.Customers.Count(c => c.WantsPopcorn));
            var seats = new HashSet<Seat>();
            for (int i = 0; i < 24; i++)
            {
                yield return Ready();
                var customer = Front;
                yield return Print();
                yield return Ready();
                desk.Interact(null);
                Assert.IsTrue(customer.HasTicket);
                Assert.IsNotNull(customer.Seat);
                Assert.IsTrue(seats.Add(customer.Seat));
            }
            Assert.AreEqual(240, game.Ledger.TicketIncome);
        }

        [UnityTest]
        public IEnumerator Overflow_PatienceStartsOnPromotion()
        {
            yield return Open(9, 0, 120);
            yield return WaitUntil(() => spawner.TicketQueue.WaitingCount == 1, 45, "overflow");
            var extra = spawner.Customers.Single(c => c.State == CustomerState.Entering);
            Assert.AreEqual(0, extra.JoinedAt);
            float now = Time.time;
            Front.Leave(false);
            Assert.AreEqual(CustomerState.TicketQueue, extra.State);
            Assert.AreEqual(now, extra.JoinedAt);
            Assert.AreEqual(8, spawner.TicketQueue.Count);
            Assert.AreEqual(0, game.Review.Count);
        }

        [UnityTest]
        public IEnumerator PopcornTimeout_WaitsInFoyerWithPenalty()
        {
            yield return Open(1, 1);
            yield return Ready();
            var customer = Front;
            customer.GiveTicket();
            Assert.AreEqual(CustomerState.PopcornQueue, customer.State);
            float mood = customer.Mood.Value;
            yield return WaitUntil(() => customer.State == CustomerState.WaitingDoor, 30, "popcorn timeout");
            Assert.AreEqual(mood - game.Config.NoPopcornPenalty, customer.Mood.Value);
            Assert.IsFalse(customer.HasPopcorn);
            Assert.AreEqual(0, spawner.PopcornQueue.Count);
        }

        [UnityTest]
        public IEnumerator NextDay_SavesAverageAndUsesFreshBooksAndIds()
        {
            yield return Open(6);
            var first = spawner.Customers[0];
            int id = first.Id;
            first.Leave(true);
            game.Ledger.SellTicket();
            float average = game.Review.Average;
            Assert.IsTrue(game.Flow.TryStartFilm());
            game.Flow.Tick(game.Config.FilmSeconds + game.Config.CleanupSeconds);
            game.Flow.StartNextDay();
            Assert.AreEqual(average, game.PreviousAverage);
            Assert.AreEqual(0, game.Review.Count);
            Assert.AreEqual(0, game.Ledger.TicketIncome);
            Assert.AreEqual(Demand.CustomersFor(6, average, game.Config), spawner.SessionCount);
            Assert.Greater(spawner.Customers.Last().Id, id);
        }
    }
}
