using System.Collections;
using System.Linq;
using Cinema.Core;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Cinema.Tests.PlayMode
{
    public class UpgradeSceneTests : PlayTestBase
    {
        private static CinemaGame Game => CinemaGame.Instance;
        private static SceneLayout Layout => Game.Spawner.Layout;

        private static void Save(bool upgraded, bool end = true)
        {
            Assert.IsTrue(new SaveStore(CinemaGame.SaveFolderOverride).Write(new SaveData
            {
                Version = SaveData.CurrentVersion, Day = 4, Cash = 10000, AtDayEnd = end,
                DayEnd = new DayEndRecord { Day = 4, Average = 3 },
                Upgrades = upgraded ? System.Enum.GetNames(typeof(Upgrade)) : System.Array.Empty<string>()
            }));
        }

        private static void Check(bool upgraded)
        {
            var seats = Layout.ActiveSeats;
            Assert.AreEqual(upgraded ? 30 : 24, seats.Length);
            Assert.AreEqual(seats.Length, Game.Spawner.Seats.Sales.Capacity);
            Assert.AreEqual(seats.Length, seats.Select(s => s.Name).Distinct().Count());
            var grid = Object.FindFirstObjectByType<TicketPanel>().GetComponent<UIDocument>().rootVisualElement.Q("seats");
            Assert.AreEqual(seats.Length, grid.Query<Button>().ToList().Count);
            foreach (var seat in seats)
            {
                int row = seats.Count(other => other.transform.position.z > seat.transform.position.z) / 6;
                Assert.AreEqual(((char)('A' + row)).ToString() + (seat.Column + 1), seat.Name);
                Assert.NotNull(grid.Q<Button>("seat-" + seat.Name));
            }
            var monitor = Object.FindFirstObjectByType<TicketMonitor>();
            foreach (var seat in seats)
                Assert.IsTrue(monitor.GetComponentsInChildren<Renderer>().Any(r => r.name == seat.Name));
            Assert.AreEqual(6, Layout.FifthRowSeats.Length);
            Assert.GreaterOrEqual(Layout.FoyerSpots.Length, seats.Length);
            foreach (var seat in Layout.FifthRowSeats)
            {
                Assert.AreEqual(upgraded, seat.gameObject.activeInHierarchy);
                Assert.AreEqual(upgraded, Game.Spawner.Seats.IndexOf(seat) >= 0);
                Assert.AreEqual(upgraded, seat.GetComponentsInChildren<Collider>().Any(c => c.enabled && c.gameObject.activeInHierarchy));
                if (upgraded)
                {
                    PathLength(Layout.HallDoorWait.position, seat.StandPoint.position, out var status);
                    Assert.AreEqual(NavMeshPathStatus.PathComplete, status);
                    PathLength(seat.StandPoint.position, Layout.Exit.position, out status);
                    Assert.AreEqual(NavMeshPathStatus.PathComplete, status);
                }
                Assert.AreEqual(!upgraded, NavMesh.SamplePosition(seat.transform.position, out _, .2f, NavMesh.AllAreas));
            }
            var visuals = Object.FindObjectsByType<UpgradeVisual>(FindObjectsSortMode.None);
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(Upgrade)), visuals.Select(v => v.upgrade).Distinct());
            var sign = visuals.Single(v => v.upgrade == Upgrade.Sign);
            var signModel = (upgraded ? sign.after : sign.before).GetComponentsInChildren<Transform>()
                .Single(t => t.name == "EntranceSign" && t.parent.name == "Visual");
            Assert.AreEqual(upgraded, signModel.GetComponentInChildren<Renderer>().sharedMaterial.IsKeywordEnabled("_EMISSION"));
            Assert.AreEqual(upgraded ? 4 : 0, sign.transform.GetComponentsInChildren<Transform>()
                .Count(t => t.name == "PosterArt" && t.position.z < 0));
            foreach (var v in visuals)
            {
                Assert.AreEqual(upgraded, v.after.activeSelf);
                if (v.before != null)
                    Assert.AreNotSame(v.before.GetComponentInChildren<Renderer>(true).sharedMaterial,
                        v.after.GetComponentInChildren<Renderer>(true).sharedMaterial);
                if (v.before != null) Assert.AreEqual(!upgraded, v.before.activeSelf);
            }
        }

        [UnityTest] public IEnumerator PurchasesWaitForMorning()
        {
            Save(false);
            yield return LoadCinema();
            foreach (Upgrade u in System.Enum.GetValues(typeof(Upgrade))) Assert.IsTrue(Game.Career.TryBuy(u));
            Check(false);
            Game.Flow.StartNextDay();
            Check(true);
        }

        [UnityTest] public IEnumerator LoadedUpgradesVisibleInMenuAndSummary()
        {
            Save(true);
            CinemaGame.MenuEnabled = true;
            yield return LoadCinema();
            Assert.IsTrue(Game.WaitingInMenu);
            Check(true);
            Game.ContinueGame();
            Assert.AreEqual(DayPhase.Summary, Game.Flow.Phase);
            Check(true);
        }

        [UnityTest] public IEnumerator LoadedMorningVisibleBeforeContinue()
        {
            Save(true, false);
            CinemaGame.MenuEnabled = true;
            yield return LoadCinema();
            Assert.IsTrue(Game.WaitingInMenu);
            Check(true);
            Game.ContinueGame();
            Check(true);
        }

        private static void StartCrowd(int count)
        {
            Game.Seed = 17;
            Game.Config.BaseCustomers = new[] { count - Game.Config.FifthRowBaseCustomers };
            Game.Config.CustomerCountVariation = 0;
            Game.Config.DemandPerStar = 0;
            Game.Config.SignBaseCustomers = 0;
            Game.Config.SneakerChance = 1;
            Game.Config.PopcornShare = 0;
            Game.Config.PatienceSeconds = 5000;
            Game.Config.CustomerWarpSeconds = 5000;
            Game.Config.SpawnWindowSeconds = 2;
            Game.Flow.StartNextDay();
            Assert.AreEqual(count, Game.Spawner.SessionCount);
            FilmSession.Instance.Door.Interact(null);
            Time.timeScale = 5;
        }

        [UnityTest] public IEnumerator SneakerCanUseSpareCapacityAboveTwentyFour()
        {
            Save(true);
            yield return LoadCinema();
            StartCrowd(24);
            yield return WaitUntil(() => Game.Spawner.Customers.Any(c => c.IsSneaker && Layout.ActiveSeats.Contains(c.Seat)),
                30, "extra seat for sneaker");
        }

        [UnityTest] public IEnumerator ThirtyReachDistinctSeatsAndLeave()
        {
            Save(true);
            yield return LoadCinema();
            StartCrowd(30);
            var spawner = Game.Spawner;
            for (int i = 0; i < 30; i++)
            {
                yield return WaitUntil(() => spawner.TicketQueue.FrontReady && spawner.TicketQueue.Front.Seat != null,
                    30, "ticket request " + i);
                var front = spawner.TicketQueue.Front;
                string requested = front.RequestedSeatName;
                Assert.AreEqual(TicketSaleResult.Sold, spawner.Desk.TrySell(front.Seat));
                yield return WaitUntil(() => front.HasTicket, 5, "ticket printed");
                Assert.AreEqual(requested, front.Seat.Name);
            }
            yield return WaitUntil(() => spawner.Seats.Seated.Count() == 30, 90, "all seated");
            Assert.AreEqual(30, spawner.Seats.Seated.Select(c => c.Seat).Distinct().Count());
            Assert.IsFalse(spawner.Customers.Any(c => c.IsSneaker));
            foreach (var c in spawner.Customers.ToArray()) c.Leave(false);
            yield return WaitUntil(() => spawner.Customers.Count == 0, 90, "everyone outside");
        }
    }
}
