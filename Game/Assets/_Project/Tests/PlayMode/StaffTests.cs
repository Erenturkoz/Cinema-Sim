using System.Collections;
using System.Linq;
using Cinema.Core;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Cinema.Tests.PlayMode
{
    public class StaffTests : PlayTestBase
    {
        private static CinemaGame Game => CinemaGame.Instance;
        private static CustomerSpawner Spawner => Game.Spawner;
        private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>();

        private static void Save(bool expanded = false, bool summary = false, int cash = 500)
        {
            Assert.IsTrue(new SaveStore(CinemaGame.SaveFolderOverride).Write(new SaveData
            {
                Version = SaveData.CurrentVersion, Day = 4, Cash = cash, AtDayEnd = summary,
                DayEnd = new DayEndRecord { Day = 4, Average = 3 },
                Staff = new[] { "Clerk", "Cleaner" },
                Upgrades = expanded ? new[] { "FifthRow" } : System.Array.Empty<string>()
            }));
        }

        private static void SetDemand(int count)
        {
            Game.Config.BaseCustomers = new[] { count - Game.Config.FifthRowBaseCustomers };
            Game.Config.CustomerCountVariation = 0;
            Game.Config.DemandPerStar = 0;
            Game.Config.PopcornShare = 0;
        }

        [UnityTest] public IEnumerator MorningOnlyAndNoCustomerOrInteractionComponents()
        {
            Save();
            CinemaGame.MenuEnabled = true;
            yield return LoadCinema();
            Assert.IsNull(Find<StaffMember>());
            Game.ContinueGame();
            Assert.IsNotNull(Find<Clerk>());
            Game.Career.SetHired(StaffRole.Cleaner, false);
            Assert.IsNotNull(Find<Cleaner>());
            foreach (var staff in Object.FindObjectsByType<StaffMember>(FindObjectsSortMode.None))
            {
                Assert.IsNull(staff.GetComponentInChildren<Customer>());
                Assert.IsNull(staff.GetComponentInChildren<IInteractable>());
                Assert.IsNull(staff.GetComponentInChildren<Collider>());
                Assert.IsNotNull(staff.GetComponentInChildren<Animator>());
            }
            Assert.AreEqual(Spawner.Customers.Count, Object.FindObjectsByType<Customer>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(0, Game.Review.Count);
            Assert.AreEqual(Spawner.Layout.ActiveSeats.Length, Enumerable.Range(0, Spawner.Seats.Sales.Capacity).Count(Spawner.Seats.Sales.IsFree));
            // Resume directly at the evening decision. No session simulation.
            var evening = Game.Career.ToSave();
            evening.AtDayEnd = true;
            evening.DayEnd = new DayEndRecord { Day = evening.Day, Average = 3 };
            Assert.IsTrue(new SaveStore(CinemaGame.SaveFolderOverride).Write(evening));
            CinemaGame.MenuEnabled = false;
            yield return ReloadCinema();
            Assert.IsNull(Find<StaffMember>());
            Game.Flow.StartNextDay();
            Assert.IsNotNull(Find<Clerk>());
            Assert.IsNull(Find<Cleaner>());
            Save(summary: true, cash: 0);
            yield return ReloadCinema();
            Assert.IsNull(Find<StaffMember>());
            Game.Flow.StartNextDay();
            Assert.IsNull(Find<StaffMember>());
        }

        [UnityTest] public IEnumerator PlayerOwnsOpenScreenAndEitherPrintFinishesOnce()
        {
            Save(true, true);
            yield return LoadCinema();
            SetDemand(9);
            Game.Config.SpawnWindowSeconds = 10;
            Game.Flow.StartNextDay();
            var queue = Spawner.TicketQueue;
            var desk = Spawner.Desk;
            var panel = Find<TicketPanel>();
            yield return WaitUntil(() => queue.FrontReady && queue.Front.Seat != null, 30, "seat request");
            Assert.IsFalse(desk.IsPrinting, "walking to the desk earns no service time");
            var first = queue.Front;
            var seat = first.Seat;
            yield return new WaitForSeconds(1.5f);
            panel.Open(desk);
            panel.Select(seat);
            yield return new WaitForSeconds(3.5f);
            Assert.AreSame(seat, panel.Selected);
            Assert.IsFalse(desk.IsPrinting);
            Assert.AreEqual(0, Game.Ledger.TicketIncome);
            panel.Sell();
            panel.Close();
            Assert.IsTrue(desk.IsPrinting);
            yield return WaitUntil(() => first.HasTicket, 3, "player print");
            Assert.AreEqual(Game.Config.TicketPrice, Game.Ledger.TicketIncome);
            yield return WaitUntil(() => queue.FrontReady && queue.Front.Seat != null, 35, "next request");
            var next = queue.Front;
            var requested = next.Seat;
            yield return new WaitForSeconds(1.5f);
            panel.Open(desk);
            Assert.IsTrue(panel.IsOpen);
            yield return null;
            panel.Close();
            float start = Time.time;
            Game.SetPaused(true);
            yield return new WaitForSecondsRealtime(.5f);
            Assert.IsFalse(desk.IsPrinting);
            Game.SetPaused(false);
            yield return WaitUntil(() => desk.IsPrinting, 5, "clerk print");
            float wait = Game.Config.ClerkSeconds - Game.Config.TicketPrintSeconds;
            Assert.That(Time.time - start, Is.InRange(wait - .1f, wait + .5f));
            panel.Open(desk);
            Assert.AreEqual(TicketSaleResult.Busy, desk.TrySell(requested));
            yield return WaitUntil(() => next.HasTicket, 3, "clerk completes under panel");
            Assert.AreSame(requested, next.Seat);
            Assert.AreEqual(2, Spawner.Seats.Sales.SoldCount);
            Assert.AreEqual(2 * Game.Config.TicketPrice, Game.Ledger.TicketIncome);
            panel.Close();
            Game.Flow.TryStartFilm();
            yield return new WaitForSeconds(4);
            Assert.AreEqual(2 * Game.Config.TicketPrice, Game.Ledger.TicketIncome);
        }

        [UnityTest] public IEnumerator ThreeIrregularTicketQueuesLoseNobodyToPatience()
        {
            foreach (int seed in new[] { 17, 42, 103 })
            {
                Save(true, true);
                yield return LoadCinema();
                Assert.IsNull(Find<StaffMember>());
                Game.Seed = seed;
                SetDemand(28);
                Game.Flow.StartNextDay();
                Assert.AreEqual(28, Spawner.SessionCount);
                Time.timeScale = 5;
                try
                {
                    var queue = Spawner.TicketQueue;
                    int sold = 0;
                    float servedAt = -1, longestGap = 0;
                    yield return WaitUntil(() =>
                    {
                        if (Spawner.Seats.Sales.SoldCount != sold)
                        {
                            sold = Spawner.Seats.Sales.SoldCount;
                            servedAt = queue.Count >= 3 ? Time.time : -1; // someone was standing behind
                        }
                        if (servedAt >= 0 && queue.FrontReady)
                        {
                            longestGap = Mathf.Max(longestGap, Time.time - servedAt);
                            servedAt = -1;
                        }
                        return Game.Review.Count > 0 || sold == 28;
                    }, 90, "ticket queue seed " + seed);
                    // The line once stalled 5.3 s behind the customer who was taking the ticket.
                    Assert.Less(longestGap, 2.75f, "next customer steps up, seed " + seed);
                    Assert.AreEqual(0, Game.Review.Count, "patience loss seed " + seed);
                    Assert.AreEqual(28 * Game.Config.TicketPrice, Game.Ledger.TicketIncome);
                    Assert.AreEqual(DayPhase.BoxOffice, Game.Flow.Phase);
                }
                finally { Time.timeScale = 1; }
            }
        }

        [UnityTest] public IEnumerator ClosedDoorAndMissingDirtDoNotPreventNearestReachableWork()
        {
            Save();
            yield return LoadCinema();
            var cleaner = Find<Cleaner>();
            Assert.AreEqual(24, Spawner.Layout.ActiveSeats.Length);
            Assert.AreEqual(4f, Game.Config.CleanerSecondsPerDirt);
            var hall = Dirt.Spawn(Spawner.Layout.ActiveSeats[0].StandPoint.position, false);
            Dirt.Spawn(new Vector3(-100, 0, -100), false);
            var here = cleaner.transform.position;
            Assert.AreEqual(99, cleaner.GetComponent<NavMeshAgent>().avoidancePriority);
            var far = Dirt.Spawn(Spawner.Layout.Foyer.position, false);
            var near = Dirt.Spawn(here, false);
            yield return WaitUntil(() => cleaner.Working, 5, "nearest");
            Assert.Less(Vector3.Distance(cleaner.transform.position, here), .25f);
            yield return new WaitForSeconds(3.6f);
            Assert.IsTrue(near != null && near.isActiveAndEnabled);
            yield return WaitUntil(() => near == null, 1, "four seconds");
            yield return WaitUntil(() => cleaner.Working, 15, "second patch");
            int completions = 0;
            far.Cleaned += _ => completions++;
            far.Clean(Game.Config.DirtCleanSeconds);
            far.Clean(1);
            Assert.AreEqual(1, completions);
            yield return null;
            Assert.IsFalse(FilmSession.Instance.Door.IsOpen);
            Assert.IsTrue(hall != null);
            var vanished = Dirt.Spawn(cleaner.transform.position, false);
            yield return WaitUntil(() => cleaner.Working, 3, "vanishing patch");
            Object.Destroy(vanished.gameObject);
            yield return null;
            FilmSession.Instance.Door.Interact(null);
            yield return WaitUntil(() => hall == null, 35, "hall with four rows");
            Assert.AreEqual(1, Dirt.All.Count);
        }

        [UnityTest] public IEnumerator FilmInterruptsHallWorkAndCleanupResumesOnFiveRows()
        {
            Save(true, true);
            yield return LoadCinema();
            SetDemand(7);
            Game.Flow.StartNextDay();
            var cleaner = Find<Cleaner>();
            Assert.AreEqual(30, Spawner.Layout.ActiveSeats.Length);
            var home = cleaner.transform.position;
            FilmSession.Instance.Door.Interact(null);
            var patch = Dirt.Spawn(Spawner.Layout.ActiveSeats[0].StandPoint.position, false);
            yield return WaitUntil(() => cleaner.Working, 30, "fifth row");
            Assert.Less(Vector3.Distance(cleaner.transform.position, patch.transform.position), 1.2f);
            Game.Flow.TryStartFilm();
            yield return null;
            Assert.IsFalse(cleaner.Working);
            yield return WaitUntil(() => Vector3.Distance(cleaner.transform.position, home) < .3f, 30, "return to foyer");
            yield return new WaitForSeconds(5);
            Assert.IsFalse(cleaner.Working);
            Assert.Less(cleaner.GetComponent<NavMeshAgent>().velocity.magnitude, .05f);
            Assert.IsTrue(patch != null);
            Game.Flow.Tick(Game.Config.FilmSeconds);
            var foyer = Dirt.Spawn(home, false);
            yield return WaitUntil(() => foyer == null && patch == null, 45, "cleanup in both rooms");
            Assert.AreEqual(DayPhase.Cleanup, Game.Flow.Phase);
        }
    }
}
