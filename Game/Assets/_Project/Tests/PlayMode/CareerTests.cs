using System.Collections;
using System.IO;
using System.Linq;
using Cinema.Core;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Cinema.Tests.PlayMode
{
    public class CareerTests : PlayTestBase
    {
        private static void Summary(CinemaGame game)
        {
            // Short phase jumps only; no customer or full-day simulation.
            for (int step = 0; step < game.Config.BaseCustomers.Length * 3
                && game.Flow.Phase != DayPhase.Summary; step++)
            {
                if (game.Flow.Phase == DayPhase.BoxOffice) game.Flow.TryStartFilm();
                else game.Flow.Tick(game.Flow.Phase == DayPhase.Film
                    ? game.Config.FilmSeconds : game.Config.CleanupSeconds);
            }
            Assert.AreEqual(DayPhase.Summary, game.Flow.Phase);
        }

        private static void Seed(int cash = 1000, bool summary = false, string[] staff = null)
        {
            Assert.IsTrue(new SaveStore(CinemaGame.SaveFolderOverride).Write(new SaveData
            {
                Version = SaveData.CurrentVersion, Day = 2, Cash = cash, PreviousAverage = 4,
                Staff = staff ?? new string[0], AtDayEnd = summary,
                DayEnd = new DayEndRecord { Day = 2, Profit = 123, Average = 4,
                    Wages = 80, NightCleaning = 10, CommentKeys = new[] { "comment.None.1" } }
            }));
        }

        [UnityTest]
        public IEnumerator ProfitDirtAndDuplicateNextDay_StayInStep()
        {
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            for (int i = 0; i < 20; i++) game.Ledger.SellTicket();
            Dirt.Spawn(game.Spawner.Layout.Entrance.position);
            Dirt.Spawn(FilmSession.Instance.HallBounds.center);
            Assert.AreEqual(1, Dirt.All.Count(d => d.InHall));
            Summary(game);
            Assert.AreEqual(10, game.DayEndRecord.NightCleaning);
            int cash = game.Career.Cash;
            Assert.AreEqual(game.DayEndRecord.Profit, cash);
            game.Flow.StartNextDay();
            game.Flow.StartNextDay();
            Assert.AreEqual(2, game.Flow.Day);
            Assert.AreEqual(game.Flow.Day, game.Career.Day);
            Assert.AreEqual(cash, game.Career.Cash);
            Assert.AreEqual(0, Dirt.All.Count);
        }

        [UnityTest]
        public IEnumerator SummaryReload_PreservesRecordAndNeverCreditsTwice()
        {
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            game.Review.Add(999, 5, MoodReason.FastTicket);
            for (int i = 0; i < 30; i++) game.Ledger.SellTicket();
            Summary(game);
            string record = JsonUtility.ToJson(game.DayEndRecord);
            int cash = game.Career.Cash;
            yield return ReloadCinema();
            game = CinemaGame.Instance;
            Assert.AreEqual(DayPhase.Summary, game.Flow.Phase);
            Assert.AreEqual(record, JsonUtility.ToJson(game.DayEndRecord));
            Assert.AreEqual(0, game.Spawner.Customers.Count);
            Assert.IsTrue(Object.FindFirstObjectByType<DayEndPanel>().IsOpen);
            game.Flow.StartNextDay();
            game.Flow.StartNextDay();
            Assert.AreEqual(cash, game.Career.Cash);
            Assert.AreEqual(2, game.Career.Day);
        }

        [UnityTest]
        public IEnumerator MidDayReload_ReplaysMorningCashAndPaysWagesOnce()
        {
            Seed(200, staff: new[] { "Clerk", "Cleaner" });
            yield return LoadCinema();
            Assert.AreEqual(60, CinemaGame.Instance.Career.Cash);
            yield return ReloadCinema();
            var game = CinemaGame.Instance;
            Assert.AreEqual(60, game.Career.Cash);
            Assert.AreEqual(140, game.Ledger.Wages);
            Assert.AreEqual(2, game.Flow.Day);
            Assert.AreEqual(game.Flow.Day, game.Career.Day);
        }

        [UnityTest]
        public IEnumerator Menu_WaitsWithoutSaving_AndReportsBothAbsentHelpersOnce()
        {
            Seed(0, staff: new[] { "Clerk", "Cleaner" });
            string before = File.ReadAllText(Path.Combine(CinemaGame.SaveFolderOverride, "save.json"));
            CinemaGame.MenuEnabled = true;
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            Assert.IsTrue(game.WaitingInMenu);
            Assert.IsTrue(game.InputLocked);
            Assert.AreEqual(0, Time.timeScale);
            Assert.AreEqual(0, game.Spawner.SessionCount);
            Assert.AreEqual(before, File.ReadAllText(Path.Combine(CinemaGame.SaveFolderOverride, "save.json")));
            int mornings = 0, messages = 0;
            game.DayStarted += () =>
            {
                mornings++;
                Assert.AreEqual(0, Dirt.All.Count);
                Assert.AreEqual(game.Flow.Day, game.Career.Day);
                Assert.AreEqual(0, game.Spawner.SessionCount, "Morning event precedes spawning.");
                Assert.AreEqual(LoadResult.Ok, new SaveStore(CinemaGame.SaveFolderOverride).Load(out var saved));
                Assert.IsFalse(saved.AtDayEnd);
                Assert.AreEqual(game.Career.Day, saved.Day);
            };
            game.MessageShown += key => { Assert.AreEqual("msg.staff_both_absent", key); messages++; };
            game.ContinueGame();
            game.ContinueGame();
            Assert.AreEqual(1, mornings);
            Assert.AreEqual(1, messages);
            Assert.AreEqual(0, game.Ledger.Wages);
            Assert.Greater(game.Spawner.SessionCount, 0);
        }

        [UnityTest]
        public IEnumerator FirstMorning_AbsentHelperIsNamedOnHud()
        {
            foreach (string role in new[] { "Clerk", "Cleaner" })
            {
                Seed(0, staff: new[] { role });
                yield return LoadCinema();
                var root = Object.FindFirstObjectByType<Hud>().GetComponent<UIDocument>().rootVisualElement;
                string key = role == "Clerk" ? "msg.staff_clerk_absent" : "msg.staff_cleaner_absent";
                Assert.AreEqual(Loc.T(key), root.Q<Label>("toast-text").text);
                Assert.IsFalse(root.Q("toast").ClassListContains("hidden"));
                Assert.AreEqual(0, CinemaGame.Instance.Ledger.Wages);
                Assert.Greater(CinemaGame.Instance.Spawner.SessionCount, 0);
            }
        }

        [UnityTest]
        public IEnumerator Menu_ContinueSummary_DoesNotBeginOrEndDayAgain()
        {
            Seed(321, summary: true);
            CinemaGame.MenuEnabled = true;
            string path = Path.Combine(CinemaGame.SaveFolderOverride, "save.json");
            string before = File.ReadAllText(path);
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            var panel = Object.FindFirstObjectByType<DayEndPanel>();
            Assert.IsFalse(panel.IsOpen);
            int mornings = 0;
            game.DayStarted += () => mornings++;
            game.ContinueGame();
            Assert.IsTrue(panel.IsOpen);
            Assert.AreEqual(0, mornings);
            Assert.AreEqual(0, game.Spawner.SessionCount);
            Assert.AreEqual(321, game.Career.Cash);
            Assert.AreEqual(80, game.DayEndRecord.Wages);
            Assert.AreEqual(10, game.DayEndRecord.NightCleaning);
            Assert.AreEqual(before, File.ReadAllText(path));
        }

        [UnityTest]
        public IEnumerator LoadResult_RemembersBackupAndUnreadable_WithoutWritingInMenu()
        {
            Seed(200);
            Seed(300);
            string path = Path.Combine(CinemaGame.SaveFolderOverride, "save.json");
            File.WriteAllText(path, "broken", new System.Text.UTF8Encoding(false));
            CinemaGame.MenuEnabled = true;
            yield return LoadCinema();
            Assert.AreEqual(LoadResult.FromBackup, CinemaGame.Instance.LoadResult);
            Assert.AreEqual(200, CinemaGame.Instance.Career.Cash);
            File.WriteAllText(Path.Combine(CinemaGame.SaveFolderOverride, "save.bak"), "broken",
                new System.Text.UTF8Encoding(false));
            yield return ReloadCinema();
            Assert.AreEqual(LoadResult.Unreadable, CinemaGame.Instance.LoadResult);
            Assert.AreEqual(0, CinemaGame.Instance.Career.Cash);
            Assert.AreEqual(1, CinemaGame.Instance.Career.Day);
            Assert.IsTrue(CinemaGame.Instance.WaitingInMenu);
        }

        [UnityTest]
        public IEnumerator NewGame_ReloadsCleanSceneAndStartsDayOne()
        {
            Seed(summary: true);
            CinemaGame.MenuEnabled = true;
            yield return LoadCinema();
            var old = CinemaGame.Instance;
            old.NewGame();
            yield return WaitUntil(() => CinemaGame.Instance != null && CinemaGame.Instance != old
                && !CinemaGame.Instance.WaitingInMenu, 20, "new game reload");
            yield return null;
            var game = CinemaGame.Instance;
            Assert.AreEqual(1, game.Flow.Day);
            Assert.AreEqual(1, game.Career.Day);
            Assert.AreEqual(0, game.Career.Cash);
            Assert.AreEqual(DayPhase.BoxOffice, game.Flow.Phase);
            Assert.AreEqual(0, Dirt.All.Count);
            Assert.IsFalse(Object.FindFirstObjectByType<DayEndPanel>().IsOpen);
        }

        [UnityTest]
        public IEnumerator FailedWrites_ContinueAndRetry_WithOneMessagePerDay()
        {
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            int messages = 0;
            game.MessageShown += key => { if (key == "msg.save_failed") messages++; };
            string temporary = Path.Combine(CinemaGame.SaveFolderOverride, "save.tmp");
            Directory.CreateDirectory(temporary);
            Assert.IsFalse(game.SaveNow());
            Assert.IsFalse(game.SaveNow());
            Assert.AreEqual(1, messages);
            Assert.IsTrue(game.Flow.TryStartFilm());
            Summary(game);
            game.Flow.StartNextDay();
            Assert.AreEqual(2, messages, "A new day may report the continuing failure once again.");
            Directory.Delete(temporary);
            Assert.IsTrue(game.SaveNow());
        }

        [UnityTest]
        public IEnumerator PurchasesAndStaffChanges_SaveImmediately_AndKeepHints()
        {
            Seed();
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            Assert.IsTrue(game.Career.TryBuy(Upgrade.FastPopcorn));
            game.Career.SetHired(StaffRole.Cleaner, true);
            var store = new SaveStore(CinemaGame.SaveFolderOverride);
            Assert.AreEqual(LoadResult.Ok, store.Load(out var saved));
            CollectionAssert.Contains(saved.Upgrades, "FastPopcorn");
            CollectionAssert.Contains(saved.Staff, "Cleaner");
            Assert.IsTrue(game.Flow.TryStartFilm());
            FilmSession.Instance.Problems.Start(ProblemType.Projector);
            Assert.IsTrue(FilmSession.Instance.Problems.ShowHintAt(0));
            Summary(game);
            yield return ReloadCinema();
            game = CinemaGame.Instance;
            game.Flow.StartNextDay();
            Assert.IsTrue(game.Flow.TryStartFilm());
            FilmSession.Instance.Problems.Start(ProblemType.Projector);
            Assert.IsFalse(FilmSession.Instance.Problems.ShowHintAt(0));
        }

        [UnityTest]
        public IEnumerator Purchases_ChangeNewRulesOnlyNextMorning()
        {
            Seed(10000);
            yield return LoadCinema();
            var game = CinemaGame.Instance;
            foreach (Upgrade upgrade in new[] { Upgrade.FastPopcorn, Upgrade.Sign,
                Upgrade.SturdyProjector, Upgrade.ComfySeats }) Assert.IsTrue(game.Career.TryBuy(upgrade));
            Assert.AreEqual(3, game.Balance.PopcornFillSeconds);
            Assert.AreEqual(70, new CustomerMood(game.Config, game.Balance.StartMood).Value);
            Assert.AreEqual(10, game.Balance.BaseCustomers(1));
            Assert.AreEqual(3, game.Balance.RepairRequiredHits);
            var who = Object.FindFirstObjectByType<Interactor>();
            Object.FindFirstObjectByType<BucketStack>().Interact(who);
            var oldBucket = who.Hand.Current.GetComponent<Bucket>();
            oldBucket.Pour(1.5f);
            Assert.IsFalse(oldBucket.Fill.IsFull);
            Assert.AreEqual(70, game.Spawner.Customers[0].Mood.Value);
            Summary(game);
            game.Seed = 123;
            int expected = Demand.SessionCustomers(Demand.CustomersFor(9, game.PreviousAverage,
                game.Config.Seats, game.Config), new System.Random(123), game.Config.Seats, game.Config);
            game.Flow.StartNextDay();
            Assert.AreEqual(expected, game.Spawner.SessionCount);
            Object.FindFirstObjectByType<BucketStack>().Interact(who);
            var bucket = who.Hand.Current.GetComponent<Bucket>();
            bucket.Pour(1.5f);
            Assert.IsTrue(bucket.Fill.IsFull);
            bucket.Consume();
            yield return WaitUntil(() => game.Spawner.Customers.Any(c => c.State != CustomerState.Leaving),
                3, "upgraded morning customer");
            Assert.AreEqual(75, game.Spawner.Customers.First(c => c.State != CustomerState.Leaving).Mood.Value);
            Assert.AreEqual(13, game.Balance.BaseCustomers(1));
            Assert.AreEqual(.4f, game.Balance.ProjectorProblemWeight);
            Assert.IsTrue(who.Hand.TryTake(Tool(ToolType.RepairKit)));
            game.Config.RepairGreenMin = 0;
            game.Config.RepairGreenMax = 1;
            game.Flow.TryStartFilm();
            FilmSession.Instance.Problems.Start(ProblemType.Projector);
            var projector = Object.FindFirstObjectByType<Cinema.Game.Projector>();
            projector.Interact(who);
            var panel = FilmSession.Instance.Problems.Panel;
            yield return null;
            Press(mouse.leftButton); yield return null; yield return null;
            Release(mouse.leftButton); yield return null;
            Assert.AreEqual(1, panel.Hits);
            Assert.IsTrue(projector.IsBroken);
            Press(mouse.leftButton); yield return null; yield return null;
            Release(mouse.leftButton); yield return null;
            Assert.IsFalse(projector.IsBroken);
            Assert.IsFalse(panel.IsOpen);
        }
    }
}
