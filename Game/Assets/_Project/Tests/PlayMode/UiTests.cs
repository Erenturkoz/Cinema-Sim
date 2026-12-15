using System.Collections;
using System.Linq;
using Cinema.Core;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;
using Object = UnityEngine.Object;

namespace Cinema.Tests.PlayMode
{
    public class UiTests : PlayTestBase
    {
        private CinemaGame game;
        private Interactor who;

        [TearDown]
        public override void TearDown()
        {
            PlayerPrefs.DeleteKey(Loc.LanguagePref);
            PlayerPrefs.DeleteKey(CinemaGame.SensitivityPref);
            Loc.Reload();
            Time.timeScale = 1;
            base.TearDown();
        }

        private IEnumerator Open(string language = "en", bool keepSensitivity = false)
        {
            if (!keepSensitivity) PlayerPrefs.DeleteKey(CinemaGame.SensitivityPref);
            Loc.SetLanguage(language);
            yield return LoadCinema();
            game = CinemaGame.Instance;
            who = Object.FindFirstObjectByType<Interactor>();
            yield return null;
        }

        private static VisualElement Root(string name) =>
            GameObject.Find(name).GetComponent<UIDocument>().rootVisualElement;
        private static string Text(string document, string label) => Root(document).Q<TextElement>(label).text;
        private static bool Shown(string document, string element) => !Root(document).Q(element).ClassListContains("hidden");

        private static void Submit(Button button)
        {
            using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = button; button.SendEvent(submit); }
        }

        private void ReachSummary()
        {
            game.Ledger.SellTicket(); game.Ledger.SellTicket(); game.Ledger.SellTicket();
            game.Ledger.SellPopcorn(); game.Ledger.SellPopcorn();
            game.Ledger.FillBucket(); game.Ledger.FillBucket();
            game.Review.Add(9001, 5, MoodReason.GotPopcorn);
            game.Review.Add(9002, 2, MoodReason.NoPopcorn);
            game.Review.Add(9003, 4, MoodReason.None);
            for (int session = 0; session < game.Config.BaseCustomers.Length; session++)
            {
                Assert.IsTrue(game.Flow.TryStartFilm());
                game.Flow.Tick(game.Config.FilmSeconds + game.Config.CleanupSeconds);
            }
            Assert.AreEqual(DayPhase.Summary, game.Flow.Phase);
        }

        [UnityTest]
        public IEnumerator Hud_ShowsClockMoneyDayAndFirstHint()
        {
            yield return Open();
            yield return null;
            Assert.AreEqual("Day 1  ·  Showing 1/3", Text("Hud", "day-label"));
            Assert.AreEqual("Film starts in", Text("Hud", "clock-label"));
            Assert.That(Text("Hud", "clock-time"), Is.EqualTo("1:30").Or.EqualTo("1:29"));
            Assert.AreEqual("0 $", Text("Hud", "money"));
            Assert.AreEqual("Nothing", Text("Hud", "held"));
            Assert.IsFalse(Shown("Hud", "row-drop"));
            Assert.AreEqual("Open the computer, choose their seat and print the ticket.", Text("Hud", "hint-text"));
            Assert.IsTrue(Shown("Hud", "hint"));
            Assert.IsFalse(Shown("Hud", "row-e"));
        }

        [UnityTest]
        public IEnumerator Hud_LateFilm_CountsUpInRed()
        {
            yield return Open();
            game.Flow.Tick(game.Config.BoxOfficeSeconds + 12.5f);
            yield return null; yield return null;
            Assert.AreEqual("Film is late", Text("Hud", "clock-label"));
            Assert.AreEqual("+0:13", Text("Hud", "clock-time"));
            Assert.IsTrue(Root("Hud").Q("clock-card").ClassListContains("late"));
        }

        [UnityTest]
        public IEnumerator Hud_ClockFollowsFilmAndCleanup()
        {
            yield return Open();
            Assert.IsTrue(game.Flow.TryStartFilm());
            game.Flow.Tick(30);
            yield return null; yield return null;
            Assert.AreEqual("Film ends in", Text("Hud", "clock-label"));
            Assert.AreEqual("2:00", Text("Hud", "clock-time"));
            game.Flow.Tick(game.Config.FilmSeconds - 30 + 10);
            yield return null; yield return null;
            Assert.AreEqual("Next showing in", Text("Hud", "clock-label"));
            Assert.AreEqual("0:50", Text("Hud", "clock-time"));
        }

        [UnityTest]
        public IEnumerator Hud_PromptRows_ShowKeyCapsForEAndHeldClick()
        {
            yield return Open();
            var player = who.GetComponentInParent<PlayerController>();
            var machine = Object.FindFirstObjectByType<PopcornMachine>();
            Object.FindFirstObjectByType<BucketStack>().Interact(who);
            player.TeleportTo(game.Spawner.Layout.PopcornStand.position, 180);
            player.LookAt(machine.transform.position + new Vector3(.65f, 1.75f, 0));
            yield return null; yield return null;
            Assert.IsTrue(Shown("Hud", "row-use"));
            Assert.AreEqual("Fill popcorn", Text("Hud", "text-use"));
            Assert.AreEqual("hold", Text("Hud", "text-hold"));
            Assert.IsFalse(Shown("Hud", "row-f"));
            Assert.AreEqual("Popcorn bucket", Text("Hud", "held"));
            Assert.IsTrue(Shown("Hud", "row-drop"));
            Assert.AreEqual("G", Text("Hud", "drop-key"));
            Assert.AreEqual("Drop", Text("Hud", "text-drop"));
            Assert.IsTrue(Shown("Hud", "bucket-bar"));
            var stack = Object.FindFirstObjectByType<BucketStack>();
            player.TeleportTo(stack.transform.position + Vector3.forward, 180);
            player.LookAt(stack.GetComponent<Collider>().bounds.center);
            yield return null; yield return null;
            Assert.AreSame(stack, who.Target, "the raycast must hit the bucket stack within interaction range");
            Assert.AreEqual("prompt.hands_full", who.PromptKey);
            Assert.IsTrue(Shown("Hud", "row-e"));
            Assert.AreEqual(Loc.T("prompt.hands_full"), Text("Hud", "text-e"));
            Loc.SetLanguage("tr");
            Assert.AreEqual("Bırak", Text("Hud", "text-drop"));
            who.Hand.Drop();
            yield return null; yield return null;
            Assert.IsFalse(Shown("Hud", "row-drop"));
        }

        [UnityTest]
        public IEnumerator Hud_Message_ShowsRefusalTextThenGoesAway()
        {
            yield return Open();
            game.ShowMessage("msg.open_door_first");
            yield return null; yield return null;
            Assert.IsTrue(Shown("Hud", "toast"));
            Assert.AreEqual("Open the hall door first", Text("Hud", "toast-text"));
            yield return WaitUntil(() => !Shown("Hud", "toast"), 4f, "message expires");
            Assert.IsFalse(Shown("Hud", "toast"));
        }

        [UnityTest]
        public IEnumerator Hints_FollowTheFirstSession_ThenStop()
        {
            yield return Open();
            var door = Object.FindFirstObjectByType<HallDoor>();
            var lights = Object.FindFirstObjectByType<LightSwitch>();
            Assert.AreEqual("hint.ticket", Hud.HintFor(game));
            door.Interact(who);
            Assert.AreEqual("hint.ticket", Hud.HintFor(game), "opening the door must not skip sales");
            foreach (var customer in game.Spawner.Customers.ToArray()) customer.Leave(false);
            Assert.AreEqual("hint.ticket", Hud.HintFor(game), "customers still to spawn need tickets");
            game.Spawner.BeginSession(0);
            Assert.AreEqual("hint.film", Hud.HintFor(game), "all ticket customers left");
            door.Close();
            Assert.AreEqual("hint.door", Hud.HintFor(game));
            game.Flow.Tick(game.Config.BoxOfficeSeconds + 1);
            Assert.AreEqual("hint.door", Hud.HintFor(game));
            door.Interact(who);
            Assert.AreEqual("hint.film", Hud.HintFor(game));
            Assert.IsTrue(game.Flow.TryStartFilm());
            Assert.AreEqual("", Hud.HintFor(game));
            game.Flow.Tick(game.Config.FilmSeconds + 1);
            Assert.AreEqual(DayPhase.Cleanup, game.Flow.Phase);
            Assert.AreEqual("hint.clean", Hud.HintFor(game), "lights are still off");
            lights.SetOn(true);
            Assert.AreEqual("", Hud.HintFor(game));
            Dirt.Spawn(game.Spawner.Layout.ActiveSeats[0].StandPoint.position);
            Assert.AreEqual("hint.clean", Hud.HintFor(game));
            game.Flow.Tick(game.Config.CleanupSeconds);
            Assert.AreEqual(1, game.Flow.Session);
            Assert.AreEqual("", Hud.HintFor(game), "no tips after the first session");
        }

        [UnityTest]
        public IEnumerator DayEnd_UsesConfiguredCommentCount()
        {
            yield return Open();
            var root = Root("DayEnd");
            var view = new DayEndView(root, new GameConfig { DayEndComments = 5 });
            view.Apply(new DayEndRecord { CommentKeys = Enumerable.Repeat("comment.None.1", 5).ToArray() });
            for (int i = 0; i < 5; i++)
                Assert.IsFalse(root.Q<Label>("comment-" + i).ClassListContains("hidden"));
            Assert.IsNull(root.Q("comment-5"));
        }

        [UnityTest]
        public IEnumerator DayEnd_ShowsLedgerAndAverage()
        {
            yield return Open();
            ReachSummary();
            yield return null; yield return null;
            Assert.IsTrue(Shown("DayEnd", "dayend"));
            Assert.AreEqual("DAY 1 COMPLETE", Text("DayEnd", "title"));
            Assert.AreEqual("30 $", Text("DayEnd", "v-tickets"));
            Assert.AreEqual("12 $", Text("DayEnd", "v-popcorn"));
            Assert.AreEqual("-122 $", Text("DayEnd", "v-expenses"));
            Assert.AreEqual("-80 $", Text("DayEnd", "v-profit"));
            Assert.IsTrue(Root("DayEnd").Q("row-profit").ClassListContains("loss"));
            Assert.AreEqual(DayEndView.Score(game.Review.Average), Text("DayEnd", "v-score"));
            int comments = Mathf.Min(3, game.Review.Count);
            for (int i = 0; i < 3; i++)
            {
                var label = Root("DayEnd").Q<Label>("comment-" + i);
                Assert.AreEqual(i < comments, !label.ClassListContains("hidden"), "comment " + i);
                if (i < comments) Assert.That(label.text, Does.StartWith("\u201C").And.Not.Contain("#comment"));
            }
            Assert.AreEqual("Next day", Text("DayEnd", "next"));
            Assert.IsTrue(game.InputLocked);
            Assert.IsTrue(game.CursorFree);
            Assert.IsTrue(Cursor.visible);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
        }

        [UnityTest]
        public IEnumerator DayEnd_ProfitInTurkish_UsesCommaScore()
        {
            yield return Open("tr");
            ReachSummary();
            yield return null; yield return null;
            Assert.AreEqual("1. GÜN BİTTİ", Text("DayEnd", "title"));
            Assert.AreEqual("Sonraki gün", Text("DayEnd", "next"));
            Assert.That(Text("DayEnd", "v-score"), Does.Contain(",").Or.Match(@"^\d,0$"));
        }

        [UnityTest]
        public IEnumerator NextDay_UsesAverageForCustomerCount()
        {
            yield return Open();
            game.Config.BaseCustomers = new[] { 10, 10, 10 };
            for (int i = 0; i < 30; i++) game.Review.Add(8000 + i, 5, MoodReason.GotPopcorn);
            ReachSummary();
            yield return null;
            float average = game.Review.Average;
            int expected = Demand.CustomersFor(10, average, game.Config.Seats, game.Config);
            Assert.Greater(expected, 10, "a good day brings more customers");
            game.Seed = 123;
            int randomized = Demand.SessionCustomers(expected, new System.Random(123), game.Config.Seats, game.Config);
            Submit(Root("DayEnd").Q<Button>("next"));
            yield return null;
            Assert.AreEqual(2, game.Flow.Day);
            Assert.AreEqual(DayPhase.BoxOffice, game.Flow.Phase);
            Assert.AreEqual(randomized, game.Spawner.SessionCount);
            Assert.IsFalse(Shown("DayEnd", "dayend"));
            Assert.IsFalse(game.InputLocked);
            Assert.IsFalse(game.CursorFree);
            Assert.AreEqual("", Hud.HintFor(game), "tips are for day one only");
        }

        [UnityTest]
        public IEnumerator Pause_StopsTimeAndFreesCursor_ResumeRestores()
        {
            yield return Open();
            yield return null;
            Press(keyboard.escapeKey); yield return null; Release(keyboard.escapeKey); yield return null;
            Assert.IsTrue(game.Paused);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(Cursor.visible);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            Assert.IsTrue(Shown("Pause", "pause"));
            float elapsed = game.Flow.Elapsed;
            yield return null; yield return null;
            Assert.AreEqual(elapsed, game.Flow.Elapsed);
            Press(keyboard.escapeKey); yield return null; Release(keyboard.escapeKey); yield return null;
            Assert.IsFalse(game.Paused);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(game.CursorFree);
            Assert.IsFalse(Cursor.visible);
            // Cursor.lockState itself is not read back here: the editor ignores a lock request while its Game view is unfocused (batch mode).
            Assert.IsFalse(Shown("Pause", "pause"));
        }

        [UnityTest]
        public IEnumerator Pause_ContinueButton_Resumes()
        {
            yield return Open();
            game.SetPaused(true);
            yield return null;
            Submit(Root("Pause").Q<Button>("continue"));
            Assert.IsFalse(game.Paused);
        }

        [UnityTest]
        public IEnumerator Pause_OnDayEndScreen_ResumeKeepsNextDayWorking()
        {
            yield return Open();
            ReachSummary();
            yield return null;
            Press(keyboard.escapeKey); yield return null; Release(keyboard.escapeKey); yield return null;
            Assert.IsTrue(game.Paused, "Esc on the day-end screen opens the pause screen");
            Assert.IsTrue(Shown("Pause", "pause"));
            Press(keyboard.escapeKey); yield return null; Release(keyboard.escapeKey); yield return null;
            Assert.IsFalse(game.Paused);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(game.InputLocked);
            Assert.IsTrue(game.CursorFree, "still on the day-end screen: the cursor stays free");
            Assert.IsTrue(Shown("DayEnd", "dayend"));
            game.SetPaused(true); yield return null;
            Submit(Root("Pause").Q<Button>("continue"));
            Assert.IsFalse(game.Paused);
            Submit(Root("DayEnd").Q<Button>("next"));
            yield return null;
            Assert.AreEqual(2, game.Flow.Day);
            Assert.IsFalse(game.InputLocked);
            Assert.IsFalse(game.CursorFree);
        }

        [UnityTest]
        public IEnumerator LanguageSwitch_UpdatesOpenScreens()
        {
            yield return Open("en");
            ReachSummary();
            game.ShowMessage("msg.open_door_first");
            game.SetPaused(true);
            yield return null; yield return null;
            Assert.AreEqual("Resume", Text("Pause", "continue"));
            Assert.AreEqual("DAY 1 COMPLETE", Text("DayEnd", "title"));
            string firstComment = Text("DayEnd", "comment-0");
            Submit(Root("Pause").Q<Button>("lang-tr"));
            yield return null; yield return null;
            Assert.AreEqual("tr", Loc.Language);
            Assert.AreEqual("tr", PlayerPrefs.GetString(Loc.LanguagePref));
            Assert.AreEqual("Devam et", Text("Pause", "continue"));
            Assert.AreEqual("Duraklatıldı", Text("Pause", "title"));
            Assert.AreEqual("1. GÜN BİTTİ", Text("DayEnd", "title"));
            Assert.AreEqual("Sonraki gün", Text("DayEnd", "next"));
            Assert.AreNotEqual(firstComment, Text("DayEnd", "comment-0"));
            Assert.That(Text("DayEnd", "comment-0"), Does.Not.Contain("#"));
            Assert.AreEqual("Önce salon kapısını aç", Text("Hud", "toast-text"));
            Assert.IsTrue(Root("Pause").Q("lang-tr").ClassListContains("on"));
            Assert.IsFalse(Root("Pause").Q("lang-en").ClassListContains("on"));
            Submit(Root("Pause").Q<Button>("lang-en"));
            yield return null;
            Assert.AreEqual("Resume", Text("Pause", "continue"));
            Assert.AreEqual("Open the hall door first", Text("Hud", "toast-text"));
        }

        [UnityTest]
        public IEnumerator Language_WithoutStoredChoice_FollowsSystemLanguage()
        {
            PlayerPrefs.DeleteKey(Loc.LanguagePref);
            Loc.Reload();
            string expected = Application.systemLanguage == SystemLanguage.Turkish ? "tr" : "en";
            Assert.AreEqual(expected, Loc.Language);
            Assert.AreEqual("#nope.key", Loc.T("nope.key"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Sensitivity_SliderChangesConfigAndPersists()
        {
            yield return Open();
            game.SetPaused(true);
            yield return null;
            var view = Object.FindFirstObjectByType<PausePanel>().View;
            view.DragToRatio(1f);
            Assert.AreEqual(game.Config.MouseSensitivityMax, game.Config.MouseSensitivity, 1e-5f);
            Assert.AreEqual(game.Config.MouseSensitivityMax, PlayerPrefs.GetFloat(CinemaGame.SensitivityPref), 1e-5f);
            Assert.AreEqual("10.0", Text("Pause", "v-sensitivity"));
            view.DragToRatio(0f);
            Assert.AreEqual(game.Config.MouseSensitivityMin, game.Config.MouseSensitivity, 1e-5f);
            view.DragToRatio(.5f);
            float chosen = game.Config.MouseSensitivity;
            game.SetPaused(false);
            yield return Open("en", true);
            Assert.AreEqual(chosen, game.Config.MouseSensitivity, 1e-5f, "the choice is restored when the game starts again");
        }

        // The real input chain: mouse device -> event system -> UI Toolkit panel -> button.
        [UnityTest]
        public IEnumerator DayEnd_NextDayButton_RespondsToRealMouseClick()
        {
            yield return Open();
            ReachSummary();
            yield return null; yield return null; yield return null;
            var root = Root("DayEnd");
            var button = root.Q<Button>("next");
            Vector2 panel = button.worldBound.center;
            Vector2 size = root.panel.visualTree.layout.size;
            Assert.Greater(size.x, 0);
            var screen = new Vector2(panel.x / size.x * Screen.width, Screen.height - panel.y / size.y * Screen.height);
            Set(mouse.position, screen);
            yield return null; yield return null;
            Press(mouse.leftButton); yield return null; yield return null;
            Release(mouse.leftButton);
            yield return WaitUntil(() => game.Flow.Day == 2, 3, "next day started by a mouse click");
            Assert.IsFalse(game.InputLocked);
        }
        [UnityTest]
        public IEnumerator Hints_TrackQueuesWalkingCustomersAndPopcornGivingUp()
        {
            yield return Open();
            foreach (var customer in game.Spawner.Customers.ToArray()) customer.Leave(false);
            game.Config.BoxOfficeSeconds = 1000;
            game.Config.PatienceSeconds = 200;
            game.Config.PopcornShare = 1;
            game.Config.SpawnWindowSeconds = 1;
            game.Spawner.BeginSession(2);
            Time.timeScale = 5;
            yield return WaitUntil(() => game.Spawner.TicketQueue.FrontReady, 20, "ticket front arrives");
            var popcorn = game.Spawner.TicketQueue.Front;
            Assert.IsTrue(popcorn.TryGiveTicket());
            Assert.AreEqual(CustomerState.PopcornQueue, popcorn.State);
            yield return WaitUntil(() => game.Spawner.TicketQueue.FrontReady && game.Spawner.PopcornQueue.FrontReady && popcorn.JoinedAt > 0,
                20, "both fronts arrive");
            var ticket = game.Spawner.TicketQueue.Front;
            string expected = ticket.JoinedAt <= popcorn.JoinedAt ? "hint.ticket" : "hint.popcorn";
            Assert.AreEqual(expected, Hud.HintFor(game), "older front takes priority");
            // A new ticket queue entry now waits less than the popcorn front.
            yield return WaitUntil(() => Time.time > popcorn.JoinedAt, 1, "clock advances beyond popcorn arrival");
            game.Spawner.TicketQueue.Remove(ticket);
            Assert.IsTrue(game.Spawner.TicketQueue.TryJoin(ticket));
            Assert.Greater(ticket.JoinedAt, popcorn.JoinedAt, "popcorn front must have waited strictly longer");
            Assert.AreEqual("hint.popcorn", Hud.HintFor(game));
            game.Flow.Tick(game.Config.BoxOfficeSeconds + 1);
            Assert.AreEqual("hint.door", Hud.HintFor(game), "lateness overrides selling");
            Object.FindFirstObjectByType<HallDoor>().Interact(who);
            Assert.AreEqual("hint.film", Hud.HintFor(game));
            // Return to an on-time clock without changing session or queues.
            game.Config.BoxOfficeSeconds = game.Flow.Elapsed + 100;
            ticket.Leave(false);
            Assert.AreEqual("hint.popcorn", Hud.HintFor(game));
            popcorn.SkipPopcorn();
            Assert.AreEqual("hint.film", Hud.HintFor(game), "gave-up popcorn customers no longer need service");
            Object.FindFirstObjectByType<HallDoor>().Close();
            Assert.AreEqual("hint.door", Hud.HintFor(game));
        }

        [UnityTest]
        public IEnumerator Refusals_AreMutedWithoutControls_AndRestoreActionControls()
        {
            yield return Open();
            var root = Root("Hud");
            var view = Object.FindFirstObjectByType<Hud>().View;
            foreach (string key in new[] { "prompt.need_bucket", "prompt.need_mop", "prompt.hands_full", "prompt.no_customer", "prompt.need_repair_kit" })
            {
                view.Apply(new HudState { Visible = true, PromptKey = key, AltPromptKey = key, UsePromptKey = key, BucketPercent = -1 });
                foreach (string row in new[] { "row-e", "row-f", "row-use" })
                {
                    Assert.IsFalse(root.Q(row).ClassListContains("hidden"));
                    Assert.IsTrue(root.Q(row).Q<Label>(className: "prompt-text").ClassListContains("muted"));
                    Assert.AreEqual(Loc.T(key), root.Q(row).Q<Label>(className: "prompt-text").text);
                    Assert.IsTrue(root.Q(row).Q(className: "keycap").ClassListContains("hidden"));
                }
                Assert.IsTrue(root.Q("text-hold").ClassListContains("hidden"));
            }
            view.Apply(new HudState { Visible = true, UsePromptKey = "prompt.fill", BucketPercent = -1 });
            Assert.IsFalse(root.Q("mouse-icon").ClassListContains("hidden"));
            Assert.IsFalse(root.Q("text-hold").ClassListContains("hidden"));
            Assert.IsFalse(root.Q("text-use").ClassListContains("muted"));
        }

        [UnityTest]
        public IEnumerator LastCleanup_ClockCountsDownToDayEnd()
        {
            yield return Open();
            for (int i = 0; i < game.Config.BaseCustomers.Length; i++)
            {
                Assert.IsTrue(game.Flow.TryStartFilm());
                game.Flow.Tick(game.Config.FilmSeconds);
                if (i < game.Config.BaseCustomers.Length - 1) game.Flow.Tick(game.Config.CleanupSeconds);
            }
            yield return null; yield return null;
            Assert.AreEqual("Day ends in", Text("Hud", "clock-label"));
            Loc.SetLanguage("tr");
            Assert.AreEqual("Günün bitmesine", Text("Hud", "clock-label"));
        }

        [UnityTest]
        public IEnumerator Lights_RefuseOnlyDuringFilm()
        {
            yield return Open();
            var lights = Object.FindFirstObjectByType<LightSwitch>();
            int refusals = 0;
            game.MessageShown += key => { if (key == "msg.film_running") refusals++; };
            lights.Interact(who);
            Assert.IsFalse(lights.On);
            Assert.IsTrue(game.Flow.TryStartFilm());
            lights.Interact(who);
            Assert.AreEqual(1, refusals);
            game.Flow.Tick(game.Config.FilmSeconds + game.Config.CleanupSeconds);
            while (game.Flow.Phase != DayPhase.Summary)
            {
                Assert.IsTrue(game.Flow.TryStartFilm());
                game.Flow.Tick(game.Config.FilmSeconds + game.Config.CleanupSeconds);
            }
            bool before = lights.On;
            lights.Interact(who);
            Assert.AreEqual(!before, lights.On);
            Assert.AreEqual(1, refusals);
        }


    }
}
