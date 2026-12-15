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

        [UnityTest]
        public IEnumerator RandomReservations_SeatMiddleSeatsWithoutRecovery()
        {
            yield return Open(24, 0, 5000);
            game.Config.CustomerWarpSeconds = 120;
            FilmSession.Instance.Door.Interact(null);
            var reserved = new List<Seat>();
            for (int i = 0; i < 24; i++)
            {
                yield return Ready();
                var customer = Front;
                yield return Print();
                desk.Interact(null);
                reserved.Add(customer.Seat);
                customer.EnterHall();
                var mover = customer.GetComponent<CustomerMover>();
                yield return WaitUntil(() =>
                {
                    Assert.IsFalse(mover.Repathed, "middle-seat route must not need stall recovery");
                    return customer.State == CustomerState.Seated;
                }, 45, "random seat reached");
                Assert.AreEqual(customer.GetComponent<NavMeshAgent>().radius, customer.GetComponent<CapsuleCollider>().radius,
                    "Sitting must retain the full aiming capsule");
            }
            Assert.IsFalse(reserved.SequenceEqual(spawner.Layout.Seats));
            Assert.AreEqual(24, reserved.Distinct().Count());
            Assert.IsTrue(reserved.Any(s => s.Column == 2 || s.Column == 3), "seed exercises middle seats");
            foreach (var seat in spawner.Layout.Seats)
            {
                PathLength(spawner.Layout.HallDoorWait.position, seat.StandPoint.position, out var status);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, status, seat.name);
            }
        }

        [UnityTest]
        public IEnumerator Arrivals_NeverShareFrameOrSpawnInstant_WithCorrectRemainingAndPopcornShare()
        {
            yield return Open(6, .5f, 600);
            float previous = -100;
            int seen = 0;
            float deadline = Time.realtimeSinceStartup + 30;
            while (spawner.RemainingToSpawn > 0 || seen < spawner.SessionCount)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "arrival schedule timed out");
                int count = spawner.Customers.Count;
                Assert.LessOrEqual(count - seen, 1, "one entrance spawn per frame");
                if (count > seen)
                {
                    float appeared = spawner.Customers[count - 1].SpawnedAt;
                    if (seen > 0) Assert.GreaterOrEqual(appeared - previous, game.Config.ArrivalMinimumSeconds - .001f);
                    previous = appeared;
                    seen = count;
                }
                Assert.AreEqual(spawner.SessionCount - count, spawner.RemainingToSpawn);
                yield return null;
            }
            Assert.AreEqual(6, spawner.SessionCount, "tutorial count is exact");
            Assert.AreEqual(3, spawner.Customers.Count(c => c.WantsPopcorn));
        }

        [UnityTest]
        public IEnumerator NextSession_UsesSeededVariableCountAndExactPopcornShare()
        {
            yield return Open(10, .5f, 600);
            game.Config.BaseCustomers = new[] { 10, 10 };
            game.Config.SpawnWindowSeconds = 15;
            Assert.IsTrue(game.Flow.TryStartFilm());
            game.Flow.Tick(game.Config.FilmSeconds);
            game.Seed = 123;
            int expected = Demand.SessionCustomers(10, new System.Random(123), game.Config);
            game.Flow.Tick(game.Config.CleanupSeconds);
            Assert.AreEqual(expected, spawner.SessionCount);
            yield return WaitUntil(() => spawner.RemainingToSpawn == 0, 15, "next session irregular arrivals");
            Assert.AreEqual(expected, spawner.Customers.Count);
            Assert.AreEqual(Mathf.RoundToInt(expected * .5f + .0001f), spawner.Customers.Count(c => c.WantsPopcorn));
        }

        private IEnumerator Print()
        {
            Assert.AreEqual("prompt.print_ticket", desk.PromptKey(null));
            desk.Interact(null);
            desk.Interact(null);
            Assert.IsFalse(desk.Printed);
            Assert.AreEqual("", desk.PromptKey(null));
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
            var buffer = new List<Customer>(game.Config.Seats) { customer };
            spawner.Seats.CollectSeated(buffer);
            Assert.IsEmpty(buffer);
            Assert.IsFalse(seat.Occupied);
            Assert.IsFalse(spawner.Seats.Seated.Any());
            customer.EnterHall();
            yield return WaitUntil(() => seat.Occupied, 45, "customer sits");
            Assert.AreSame(customer, spawner.Seats.Near(seat.SitPoint.position, 1).Single());
            spawner.Seats.CollectSeated(buffer);
            Assert.AreSame(customer, buffer.Single());
            spawner.Seats.CollectNear(spawner.Layout.Exit.position, 1, buffer);
            Assert.IsEmpty(buffer);
            spawner.Seats.CollectNear(seat.SitPoint.position, 1, buffer);
            Assert.AreSame(customer, buffer.Single());
            customer.Leave(true);
            customer.Leave(true);
            spawner.Seats.CollectSeated(buffer);
            Assert.IsEmpty(buffer);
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
            yield return AttemptAtExpiry(0);
        }

        [UnityTest]
        public IEnumerator TicketPastExpiry_AlwaysLeavesWithoutSale()
        {
            yield return AttemptAtExpiry(1);
        }

        private IEnumerator AttemptAtExpiry(float delay)
        {
            yield return Open();
            yield return Ready();
            var customer = Front;
            yield return Print();
            // Force the desk to resolve expiry first, before the customer's next Update.
            customer.enabled = false;
            yield return WaitUntil(() => Time.time - customer.JoinedAt >= game.Config.PatienceSeconds + delay,
                30, "ticket offer at or after expiry");
            float elapsed = Time.time - customer.JoinedAt;
            desk.Interact(null);
            customer.enabled = true;
            int sales = game.Ledger.TicketIncome / game.Config.TicketPrice;
            int departures = customer.State == CustomerState.Leaving ? 1 : 0;
            if (elapsed == game.Config.PatienceSeconds)
                Assert.AreEqual(1, sales + departures);
            else
            {
                Assert.AreEqual(1, departures);
                Assert.AreEqual(0, sales);
            }
            Assert.AreEqual(sales == 1, customer.HasTicket);
            Assert.AreEqual(departures, game.Review.Count);
            Assert.AreEqual(departures == 1, desk.Printed);
        }

        [UnityTest]
        public IEnumerator LongWalk_NeverRepathsOrWarps()
        {
            yield return Open();
            yield return Ready();
            var customer = Front;
            var mover = customer.GetComponent<CustomerMover>();
            // Drive the two walking legs directly to exclude the sit and stand snaps.
            customer.enabled = false;
            Vector3 slot = spawner.Layout.TicketQueue[0].position;
            Vector3 farthest = slot;
            float longest = 0;
            foreach (var seat in spawner.Layout.Seats)
            {
                float length = PathLength(slot, seat.StandPoint.position, out var status);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, status);
                if (length <= longest) continue;
                longest = length;
                farthest = seat.StandPoint.position;
            }
            Assert.Greater(longest, game.Config.CustomerWalkSpeed * game.Config.CustomerWarpSeconds);
            yield return WalkWithoutRecovery(mover, farthest);
            yield return WalkWithoutRecovery(mover, spawner.Layout.Exit.position);
        }

        private IEnumerator WalkWithoutRecovery(CustomerMover mover, Vector3 target)
        {
            Vector3 previous = mover.transform.position;
            float length = PathLength(previous, target, out var status);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, status);
            float speed = game.Config.CustomerWalkSpeed;
            float budget = 2 * length / speed;
            float deadline = Time.time + budget;
            float realDeadline = Time.realtimeSinceStartup + budget;
            Assert.IsTrue(mover.MoveTo(target));
            do
            {
                yield return null;
                Vector3 current = mover.transform.position;
                Assert.IsFalse(mover.Repathed);
                Assert.Less(Vector3.Distance(previous, current), speed * Time.deltaTime * 2 + .05f);
                Assert.Less(Time.time, deadline, "walk exceeded path-based time limit");
                Assert.Less(Time.realtimeSinceStartup, realDeadline, "walk timed out");
                previous = current;
            } while (!mover.Arrived);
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
        public IEnumerator JitterWithinHalfMeter_DoesNotPostponeRecovery()
        {
            yield return Open();
            var customer = spawner.Customers[0];
            customer.enabled = false;
            var mover = customer.GetComponent<CustomerMover>();
            var agent = customer.GetComponent<NavMeshAgent>();
            agent.speed = 0;
            Vector3 origin = customer.transform.position;
            Assert.IsTrue(mover.MoveTo(spawner.Layout.TicketQueue[0].position));
            float start = Time.time;
            for (int i = 1; i <= 9; i++)
            {
                yield return WaitUntil(() => Time.time - start >= i, 5, "jitter interval");
                Assert.IsTrue(agent.Warp(origin + Vector3.right * (i % 2 == 0 ? .2f : -.2f)));
            }
            Assert.IsTrue(mover.Repathed);
            yield return WaitUntil(() => mover.Arrived, 5, "jitter recovery");
            Assert.That(Time.time - start, Is.InRange(9.6f, 10.5f));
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
            Assert.IsTrue(customer.TryGiveTicket());
            Assert.AreEqual(CustomerState.PopcornQueue, customer.State);
            Assert.AreEqual(0, customer.JoinedAt);
            yield return WaitUntil(() => spawner.PopcornQueue.FrontReady && customer.JoinedAt > 0,
                30, "patience starts at popcorn slot");
            float joined = customer.JoinedAt;
            float mood = customer.Mood.Value;
            yield return WaitUntil(() => customer.State == CustomerState.WaitingDoor, 30, "popcorn timeout");
            Assert.GreaterOrEqual(Time.time - joined, game.Config.PatienceSeconds);
            Assert.AreEqual(mood - game.Config.NoPopcornPenalty, customer.Mood.Value);
            Assert.IsFalse(customer.HasPopcorn);
            Assert.AreEqual(0, spawner.PopcornQueue.Count);
        }

        [UnityTest]
        public IEnumerator PopcornOverflow_WaitsForPhysicalSlotBeforeStartingPatience()
        {
            yield return Open(9, 1, 600);
            Customer extra = null;
            for (int i = 0; i < 9; i++)
            {
                yield return Ready();
                extra = Front;
                Assert.IsTrue(extra.TryGiveTicket());
            }
            var mover = extra.GetComponent<CustomerMover>();
            Assert.AreEqual(1, spawner.PopcornQueue.WaitingCount);
            yield return WaitUntil(() => mover.Arrived, 30, "overflow position");
            yield return null;
            Assert.AreEqual(0, extra.JoinedAt);
            spawner.PopcornQueue.Front.Leave(false);
            Assert.AreEqual(0, spawner.PopcornQueue.WaitingCount);
            Assert.IsFalse(mover.Arrived);
            Assert.AreEqual(0, extra.JoinedAt);
            yield return WaitUntil(() => extra.JoinedAt > 0, 30, "promoted customer reaches slot");
            Assert.IsTrue(mover.Arrived);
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
            game.Seed = 123;
            int expected = Demand.SessionCustomers(Demand.CustomersFor(6, average, game.Config), new System.Random(123), game.Config);
            game.Flow.StartNextDay();
            Assert.AreEqual(average, game.PreviousAverage);
            Assert.AreEqual(0, game.Review.Count);
            Assert.AreEqual(0, game.Ledger.TicketIncome);
            Assert.AreEqual(expected, spawner.SessionCount);
            yield return WaitUntil(() => spawner.Customers.Count > 0, 3, "first arrival on next day");
            Assert.Greater(spawner.Customers.Last().Id, id);
        }
    }
}
