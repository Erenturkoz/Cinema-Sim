using System.Collections;
using System.Linq;
using Cinema.Core;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Projector = Cinema.Game.Projector;

namespace Cinema.Tests.PlayMode
{
    public class ProblemTests : PlayTestBase
    {
        private CinemaGame game;
        private ProblemRunner runner;
        private RepairPanel panel;
        private Projector projector;
        private Interactor who;
        private Customer[] audience;
        private Customer Talker => audience.Single(c => c.GetComponent<PhoneTalk>().IsTalking);

        private IEnumerator Film(int count = 1)
        {
            void Configure(Scene scene, LoadSceneMode mode)
            {
                game = CinemaGame.Instance;
                game.Seed = 17;
                game.Config.BaseCustomers = new[] { count, count, count };
                game.Config.PopcornShare = 0;
                game.Config.SpawnWindowSeconds = 0;
                game.Config.PhoneResumeMinSeconds = game.Config.PhoneResumeMaxSeconds = 2;
            }
            SceneManager.sceneLoaded += Configure;
            try { yield return LoadCinema(); }
            finally { SceneManager.sceneLoaded -= Configure; }
            runner = Object.FindFirstObjectByType<ProblemRunner>();
            panel = Object.FindFirstObjectByType<RepairPanel>();
            projector = Object.FindFirstObjectByType<Projector>();
            who = Object.FindFirstObjectByType<Interactor>();
            var spawner = game.Spawner;
            audience = spawner.Customers.ToArray();
            Assert.AreEqual(count, audience.Length);
            FilmSession.Instance.Door.Interact(who);
            foreach (var c in audience)
            {
                Assert.IsTrue(spawner.TicketQueue.TryJoin(c));
                var agent = c.GetComponent<NavMeshAgent>();
                Assert.IsTrue(agent.Warp(spawner.Layout.TicketQueue[0].position));
                Assert.IsTrue(c.TryGiveTicket());
                game.Ledger.SellTicket();
                Assert.IsTrue(agent.Warp(c.Seat.StandPoint.position));
                yield return WaitUntil(() => c.State == CustomerState.Seated, 5, "customer seated");
            }
            Assert.IsTrue(projector.TryStart());
        }

        [UnityTest]
        public IEnumerator BrokenProjector_HurtsEveryone_HalfPointPerSecond()
        {
            yield return Film(2);
            float start = game.Flow.Elapsed;
            projector.Break();
            game.Flow.Tick(4);
            Assert.IsTrue(projector.IsBroken);
            Assert.AreEqual(1, runner.ActiveCount);
            Assert.AreEqual(start + 4, game.Flow.Elapsed, .001f);
            foreach (var c in audience) Assert.AreEqual(78, c.Mood.Value);
        }

        [UnityTest]
        public IEnumerator Spill_HurtsOnlyWithin2Meters()
        {
            yield return Film(4);
            runner.Start(ProblemType.Spill);
            var point = Dirt.All.Single().transform.position;
            PathLength(game.Spawner.Layout.Entrance.position, point, out var status);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, status);
            game.Flow.Tick(4);
            foreach (var c in audience)
                Assert.AreEqual(Vector3.Distance(point, c.transform.position) <= 2 ? 78 : 80, c.Mood.Value);
            Assert.IsTrue(audience.Any(c => c.Mood.Value == 78));
            Assert.IsTrue(audience.Any(c => c.Mood.Value == 80));
        }

        [UnityTest]
        public IEnumerator PhoneTalker_HurtsNeighboursNotSelf()
        {
            yield return Film(2);
            runner.Start(ProblemType.Phone);
            game.Flow.Tick(4);
            Assert.AreEqual(80, Talker.Mood.Value);
            Assert.AreEqual(78, audience.Single(c => c != Talker).Mood.Value);
            Assert.IsNotNull(Talker.GetComponentInChildren<Light>());
        }

        [UnityTest]
        public IEnumerator FixedWithin15Seconds_GivesFastFixToAffected()
        {
            yield return Film(2);
            runner.Start(ProblemType.Projector);
            game.Flow.Tick(10);
            runner.Solve(ProblemType.Projector, projector);
            Assert.IsFalse(projector.IsBroken);
            foreach (var c in audience) Assert.AreEqual(80, c.Mood.Value);
        }

        [UnityTest]
        public IEnumerator SpillCleanedInTime_GivesFastFixOnce()
        {
            yield return Film(2);
            runner.Start(ProblemType.Spill);
            game.Flow.Tick(2);
            var dirt = Dirt.All.Single();
            dirt.Clean(2);
            dirt.Clean(2);
            game.Flow.Tick(1);
            Assert.AreEqual(0, runner.ActiveCount);
            foreach (var c in audience) Assert.AreEqual(84, c.Mood.Value);
        }

        private void OpenPanel()
        {
            Assert.IsTrue(who.Hand.TryTake(Tool(ToolType.RepairKit)));
            projector.Interact(who);
            Assert.IsTrue(panel.IsOpen && game.InputLocked);
        }

        [UnityTest]
        public IEnumerator Repair_NeedsRepairKit()
        {
            yield return Film();
            runner.Start(ProblemType.Projector);
            Assert.AreEqual("prompt.need_repair_kit", projector.PromptKey(who));
            projector.Interact(who);
            Assert.IsFalse(panel.IsOpen || game.InputLocked);
            OpenPanel();
            var player = who.GetComponentInParent<PlayerController>();
            var start = player.transform.position;
            Press(keyboard.wKey);
            yield return null; yield return null;
            Release(keyboard.wKey);
            Assert.Less(Vector3.ProjectOnPlane(player.transform.position - start, Vector3.up).magnitude, .001f);
        }

        [UnityTest]
        public IEnumerator RepairPanel_EscKeepsHits()
        {
            yield return Film();
            game.Config.RepairGreenMin = 0;
            game.Config.RepairGreenMax = 1;
            runner.Start(ProblemType.Projector);
            OpenPanel();
            Press(mouse.leftButton); yield return null; yield return null;
            Release(mouse.leftButton); yield return null;
            Assert.AreEqual(1, panel.Hits);
            Press(keyboard.escapeKey); yield return null; yield return null;
            Release(keyboard.escapeKey); yield return null;
            Assert.IsFalse(panel.IsOpen || game.InputLocked || game.Paused);
            projector.Interact(who);
            Assert.AreEqual(1, panel.Hits);
            for (int i = 0; i < 2; i++)
            {
                Press(keyboard.eKey); yield return null; yield return null;
                Release(keyboard.eKey); yield return null;
            }
            Assert.IsFalse(projector.IsBroken || game.InputLocked || panel.IsOpen);
            Assert.AreEqual(0, runner.ActiveCount);
        }

        [UnityTest]
        public IEnumerator FilmEndsDuringRepair_ClosesPanelAndUnlocksInput()
        {
            yield return Film();
            runner.Start(ProblemType.Projector);
            OpenPanel();
            game.Flow.Tick(game.Config.FilmSeconds);
            Assert.IsFalse(panel.IsOpen || game.InputLocked);
            Assert.AreEqual(0, runner.ActiveCount);
            Assert.AreEqual(MoodReason.ProjectorBroken, game.Review.PickComments(1, game.Random)[0].reason);
        }

        [UnityTest]
        public IEnumerator NextFilm_ScreenWorksAfterUnrepairedBreak()
        {
            yield return Film();
            runner.Start(ProblemType.Projector);
            game.Flow.Tick(game.Config.FilmSeconds + game.Config.CleanupSeconds);
            FilmSession.Instance.Door.Interact(who);
            Assert.IsTrue(projector.TryStart());
            Assert.IsFalse(projector.IsBroken);
            var surface = Object.FindFirstObjectByType<FilmScreen>().transform.Find("Visual/Surface");
            Assert.Greater(surface.GetComponent<Renderer>().material.GetColor("_EmissionColor").b, .9f);
        }

        [UnityTest]
        public IEnumerator WarnSuccess_StopsForGood()
        {
            yield return Film(2);
            game.Config.WarnSuccessProbability = 1;
            runner.Start(ProblemType.Phone);
            var caller = Talker;
            game.Flow.Tick(2);
            caller.Warn();
            game.Flow.Tick(4);
            Assert.AreEqual(0, runner.ActiveCount);
            Assert.AreEqual(84, audience.Single(c => c != caller).Mood.Value);
            Assert.AreEqual(80, caller.Mood.Value);
        }

        [UnityTest]
        public IEnumerator Phone_SilentAfterWarning_DoesNotCountAsActive()
        {
            yield return Film();
            game.Config.WarnSuccessProbability = 0;
            runner.Start(ProblemType.Phone);
            var caller = Talker;
            caller.Warn();
            runner.Start(ProblemType.Phone);
            game.Flow.Tick(1);
            Assert.AreEqual(0, runner.ActiveCount);
            Assert.IsNull(caller.GetComponentInChildren<Light>());
        }

        [UnityTest]
        public IEnumerator WarnFail_ResumesWhenFewerThanTwoActive()
        {
            yield return Film();
            game.Config.WarnSuccessProbability = 0;
            runner.Start(ProblemType.Phone);
            var caller = Talker;
            caller.Warn();
            runner.Start(ProblemType.Projector);
            runner.Start(ProblemType.Spill);
            game.Flow.Tick(3);
            Assert.AreEqual(2, runner.ActiveCount);
            Assert.IsFalse(caller.GetComponent<PhoneTalk>().IsTalking);
            Dirt.All.Single().Clean(2);
            game.Flow.Tick(1);
            Assert.AreSame(caller, Talker);
            Assert.AreEqual(2, runner.ActiveCount);
        }

        [UnityTest]
        public IEnumerator EjectPhoneTalker_OneStar_NoRefund()
        {
            yield return Film();
            runner.Start(ProblemType.Phone);
            Talker.Eject();
            Assert.AreEqual(0, runner.ActiveCount);
            Assert.AreEqual(10, game.Ledger.TicketIncome);
            Assert.AreEqual(1, game.Review.Average);
            Assert.AreEqual(MoodReason.EjectedPhone, audience[0].Mood.StrongestReason);
        }

        [UnityTest]
        public IEnumerator EjectInnocent_OneStar_Refund_NeighboursLose10()
        {
            yield return Film(3);
            audience[0].AltInteract(who);
            Assert.AreEqual(20, game.Ledger.TicketIncome);
            Assert.AreEqual(1, game.Review.Average);
            Assert.AreEqual(MoodReason.EjectedUnfairly, audience[0].Mood.StrongestReason);
            Assert.AreEqual(70, audience[1].Mood.Value);
            Assert.AreEqual(80, audience[2].Mood.Value);
        }

        [UnityTest]
        public IEnumerator EjectedCustomer_ReviewsOnce()
        {
            yield return Film();
            runner.Start(ProblemType.Spill);
            var customer = audience[0];
            customer.Eject();
            customer.Eject();
            Assert.IsTrue(customer.GetComponent<NavMeshAgent>().enabled);
            Assert.AreEqual(CustomerState.Leaving, customer.State);
            runner.Start(ProblemType.Spill);
            runner.Start(ProblemType.Phone);
            Assert.AreEqual(0, runner.ActiveCount);
            Assert.AreEqual(1, Dirt.All.Count);
            game.Flow.Tick(game.Config.FilmSeconds);
            Assert.AreEqual(1, game.Review.Count);
            Assert.AreEqual(0, game.Ledger.TicketIncome);
        }

        [UnityTest]
        public IEnumerator SeatedCustomer_FromAisle_EWarns_AndFrontRowCanAim()
        {
            yield return Film();
            var c = audience[0];
            var player = who.GetComponentInParent<PlayerController>();
            string message = null;
            game.MessageShown += key => message = key;
            foreach (var offset in new[] { Vector3.left * 1.3f, Vector3.forward * 1.1f })
            {
                player.TeleportTo(c.Seat.transform.position + offset, 0);
                player.LookAt(c.transform.position + Vector3.up * .85f);
                yield return null; yield return null;
                Assert.AreSame(c, who.Target);
                Assert.AreEqual("prompt.warn", who.PromptKey);
                Assert.AreEqual("prompt.eject", who.AltPromptKey);
                message = null;
                Press(keyboard.eKey); yield return null; yield return null;
                Release(keyboard.eKey); yield return null;
                Assert.AreEqual("msg.warned_innocent", message);
                Assert.AreEqual(80, c.Mood.Value);
            }
        }

        [UnityTest]
        public IEnumerator Tutorial_DirectorStartsBothSymptoms_AndCleanupDetachesDirt()
        {
            yield return Film(2);
            game.Flow.Tick(120 - game.Flow.Elapsed);
            Assert.AreEqual(1, runner.ActiveCount);
            game.Flow.Tick(15);
            Assert.AreEqual(2, runner.ActiveCount);
            Assert.IsNotNull(Talker);
            var dirt = Dirt.All.Single();
            game.Flow.Tick(15);
            Assert.AreEqual(0, runner.ActiveCount);
            var before = audience[0].Mood.Value;
            dirt.Clean(2);
            Assert.AreEqual(before, audience[0].Mood.Value);
            Assert.IsFalse(audience.Any(c => c.GetComponent<PhoneTalk>().IsTalking));
        }

        [UnityTest]
        public IEnumerator Projector_OnlyBreaksOnce_AndLateRepairHasNoBonus()
        {
            yield return Film();
            runner.Start(ProblemType.Projector);
            game.Flow.Tick(16);
            var mood = audience[0].Mood.Value;
            projector.Repair();
            Assert.AreEqual(mood, audience[0].Mood.Value);
            runner.Start(ProblemType.Projector);
            Assert.IsFalse(projector.IsBroken);
        }

        [UnityTest]
        public IEnumerator ResumedPhone_UsesLatestStartForBonus_AndCannotResumeAtFilmEdge()
        {
            yield return Film(2);
            game.Config.FilmEdge = 50;
            game.Config.WarnSuccessProbability = 0;
            runner.Start(ProblemType.Phone);
            var caller = Talker;
            var neighbour = audience.Single(c => c != caller);
            game.Flow.Tick(16);
            caller.Warn();
            Assert.AreEqual(72, neighbour.Mood.Value);
            game.Flow.Tick(2);
            Assert.AreSame(caller, Talker);
            game.Config.WarnSuccessProbability = 1;
            game.Flow.Tick(1);
            caller.Warn();
            Assert.AreEqual(76.5f, neighbour.Mood.Value);
            runner.Start(ProblemType.Phone);
            game.Config.WarnSuccessProbability = 0;
            Talker.Warn();
            game.Flow.Tick(82);
            Assert.AreEqual(0, runner.ActiveCount);
        }

        [UnityTest]
        public IEnumerator PhoneIcon_OnlyVisibleWithinSixMeters()
        {
            yield return Film();
            runner.Start(ProblemType.Phone);
            var icon = Talker.transform.Find("Icons/Talking").gameObject;
            Assert.IsFalse(icon.activeInHierarchy);
            var player = who.GetComponentInParent<PlayerController>();
            player.TeleportTo(Talker.Seat.transform.position + Vector3.left * 4, 90);
            yield return null; yield return null;
            Assert.IsTrue(icon.activeInHierarchy);
            game.Config.PhoneIconMeters = 3;
            yield return null; yield return null;
            Assert.IsFalse(icon.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator TwoSpills_PreferDistinctSeats_AndCleanIndependently()
        {
            yield return Film(2);
            runner.Start(ProblemType.Spill);
            runner.Start(ProblemType.Spill);
            Assert.AreEqual(2, runner.ActiveCount);
            Assert.Greater(Vector3.Distance(Dirt.All[0].transform.position, Dirt.All[1].transform.position), .8f);
            Dirt.All[0].Clean(2);
            Assert.AreEqual(1, runner.ActiveCount);
            game.Flow.Tick(2);
            foreach (var c in audience) Assert.AreEqual(84, c.Mood.Value);
        }

        [UnityTest]
        public IEnumerator TroubleCard_ShowsSymptomAndHintOnlyOnFirstOccurrence()
        {
            yield return Film();
            var root = Object.FindFirstObjectByType<Hud>().GetComponent<UIDocument>().rootVisualElement;
            runner.Start(ProblemType.Spill);
            yield return null; yield return null;
            Assert.IsFalse(root.Q("trouble").ClassListContains("hidden"));
            Assert.AreEqual(Loc.T("hud.trouble.spill"), root.Q<Label>("trouble-0").text);
            Assert.IsFalse(root.Q("trouble-hint-0").ClassListContains("hidden"));
            Dirt.All.Single().Clean(2);
            runner.Start(ProblemType.Spill);
            yield return null; yield return null;
            Assert.IsTrue(root.Q("trouble-hint-0").ClassListContains("hidden"));
        }
    }
}
