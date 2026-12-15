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

        private void MakeNeighbours()
        {
            audience[1].transform.position = audience[0].transform.position + Vector3.right;
        }

        private IEnumerator Film(int count = 1)
        {
            void Configure(Scene scene, LoadSceneMode mode)
            {
                game = CinemaGame.Instance;
                game.Seed = 17;
                game.Config.BaseCustomers = new[] { count, count, count };
                game.Config.PopcornShare = 0;
                game.Config.SpawnWindowSeconds = 0;
                game.Config.PatienceSeconds = 600;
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
            yield return WaitUntil(() => spawner.RemainingToSpawn == 0, count * game.Config.ArrivalMinimumSeconds + 10,
                "staggered audience arrivals");
            audience = spawner.Customers.ToArray();
            Assert.AreEqual(count, audience.Length);
            foreach (var c in audience)
                if (c.State == CustomerState.Entering) spawner.TicketQueue.TryJoin(c);
            FilmSession.Instance.Door.Interact(who);
            for (int i = 0; i < count; i++)
            {
                yield return WaitUntil(() => spawner.TicketQueue.Front != null, 15, "audience joins ticket queue");
                var c = spawner.TicketQueue.Front;
                var agent = c.GetComponent<NavMeshAgent>();
                Assert.IsTrue(agent.Warp(spawner.Layout.TicketQueue[0].position));
                Assert.IsTrue(c.TryGiveTicket());
                game.Ledger.SellTicket();
                Assert.IsTrue(agent.Warp(c.Seat.StandPoint.position));
                yield return WaitUntil(() => c.State == CustomerState.Seated, 5, "customer seated");
            }
            Assert.IsTrue(projector.TryStart());
            // Sit moves the capsule Transform with autoSyncTransforms disabled.
            // Two render frames need not include a physics step in batch mode.
            Physics.SyncTransforms();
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
            audience[0].transform.position = point + Vector3.right * .5f;
            audience[1].transform.position = point + Vector3.right * 4;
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
            // Random reservations can be far apart. This test specifically needs neighbours.
            MakeNeighbours();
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
            var affected = audience.Where(c => Vector3.Distance(c.transform.position, dirt.transform.position) <= game.Config.NearMeters).ToArray();
            dirt.Clean(2);
            dirt.Clean(2);
            game.Flow.Tick(1);
            Assert.AreEqual(0, runner.ActiveCount);
            foreach (var c in audience) Assert.AreEqual(affected.Contains(c) ? 84 : 80, c.Mood.Value);
            Assert.IsNotEmpty(affected);
        }

        private void OpenPanel()
        {
            Assert.IsTrue(who.Hand.TryTake(Tool(ToolType.RepairKit)));
            projector.Interact(who);
            Assert.IsTrue(panel.IsOpen && game.InputLocked);
        }

        private void AssertSeatedTarget(Customer expected)
        {
            var view = who.GetComponent<Camera>().transform;
            Assert.IsTrue(Physics.Raycast(view.position, view.forward, out var hit, game.Config.InteractDistance,
                ~(1 << GameLayers.PlayerIndex), QueryTriggerInteraction.Ignore),
                $"No hit from {view.position} toward {view.forward}; customer bounds: {expected.GetComponent<Collider>().bounds}");
            Assert.AreSame(expected, hit.collider.GetComponentInParent<Customer>(),
                $"First collider was {hit.collider.name} at {hit.distance} m");
            Assert.AreSame(expected, who.Target);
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
            var kit = who.Hand.Current;
            yield return WaitUntil(() => who.Hand.GetComponent<PlayerArms>().Playing == "Repair", 2, "repair arms");
            Assert.IsFalse(kit.transform.Find("Visual").gameObject.activeSelf);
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
            yield return WaitUntil(() => who.Hand.Current.transform.Find("Visual").gameObject.activeSelf, 2, "kit restored after escape");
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
            yield return WaitUntil(() => who.Hand.Current.transform.Find("Visual").gameObject.activeSelf, 2, "kit restored after film end");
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
            MakeNeighbours();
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
            MakeNeighbours();
            audience[2].transform.position = audience[0].transform.position + Vector3.right * 4;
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
                AssertSeatedTarget(c);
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
            MakeNeighbours();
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
            Vector3 first = Dirt.All[0].transform.position, second = Dirt.All[1].transform.position;
            Dirt.All[0].Clean(2);
            Assert.AreEqual(1, runner.ActiveCount);
            game.Flow.Tick(2);
            foreach (var c in audience)
            {
                float expected = 80;
                if (Vector3.Distance(c.transform.position, first) <= game.Config.NearMeters) expected += game.Config.FastFixBonus;
                if (Vector3.Distance(c.transform.position, second) <= game.Config.NearMeters) expected -= 2 * game.Config.SufferPerSecond;
                Assert.AreEqual(expected, c.Mood.Value);
            }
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

        [UnityTest]
        public IEnumerator Repair_DefaultZone_RealPressAtStartMisses_ThenGreenHits()
        {
            yield return Film();
            projector.Break();
            OpenPanel();
            Press(keyboard.eKey); yield return null; yield return null;
            Release(keyboard.eKey); yield return null;
            Assert.AreEqual(0, panel.Hits, "a press at the starting position must miss");
            var needle = panel.GetComponent<UIDocument>().rootVisualElement.Q("needle");
            yield return WaitUntil(() => needle.style.left.value.value >= 45 && needle.style.left.value.value <= 55,
                4, "default needle enters the middle of the green zone");
            Press(keyboard.eKey); yield return null; yield return null;
            Release(keyboard.eKey); yield return null;
            Assert.AreEqual(1, panel.Hits);
        }

        [UnityTest]
        public IEnumerator SilentTalker_AfterEitherWarning_RemainsResponsible()
        {
            foreach (float chance in new[] { 0f, 1f })
            {
                yield return Film(2);
                MakeNeighbours();
                game.Config.WarnSuccessProbability = chance;
                runner.Start(ProblemType.Phone);
                var caller = Talker;
                caller.Warn();
                string message = null;
                game.MessageShown += key => message = key;
                caller.Warn();
                Assert.AreEqual("msg.phone_already_quiet", message);
                var neighbour = audience.Single(c => c != caller);
                float before = neighbour.Mood.Value;
                caller.Eject();
                Assert.AreEqual(20, game.Ledger.TicketIncome);
                Assert.AreEqual(MoodReason.EjectedPhone, caller.Mood.StrongestReason);
                Assert.AreEqual(before + (chance == 0 ? game.Config.FastFixBonus : 0), neighbour.Mood.Value);
            }
        }

        [UnityTest]
        public IEnumerator SolvedCaller_IsNotSelectedAgain()
        {
            yield return Film();
            game.Config.WarnSuccessProbability = 1;
            runner.Start(ProblemType.Phone);
            Talker.Warn();
            runner.Start(ProblemType.Phone);
            Assert.AreEqual(0, runner.ActiveCount);
        }

        [UnityTest]
        public IEnumerator DepartedAffectedCustomer_DoesNotReceiveFastFix()
        {
            yield return Film(2);
            projector.Break();
            var c = audience[0];
            c.Leave(true);
            float mood = c.Mood.Value;
            projector.Repair();
            Assert.AreEqual(mood, c.Mood.Value);
        }

        [UnityTest]
        public IEnumerator Repair_DefaultNeedleMoves_PauseFreezes_ClockAndTroubleRemainVisible()
        {
            yield return Film(2);
            projector.Break();
            runner.Start(ProblemType.Phone);
            OpenPanel();
            yield return null; yield return null;
            var hud = Object.FindFirstObjectByType<Hud>().GetComponent<UIDocument>().rootVisualElement;
            Assert.IsFalse(hud.Q("hud").ClassListContains("hidden"));
            Assert.AreNotEqual(DisplayStyle.None, hud.Q("hud").resolvedStyle.display);
            Assert.IsFalse(hud.Q("trouble").ClassListContains("hidden"));
            Assert.AreNotEqual(DisplayStyle.None, hud.Q("clock-card").resolvedStyle.display);
            Assert.AreEqual(Loc.T("hud.trouble.projector"), hud.Q<Label>("trouble-0").text);
            Assert.AreEqual(Loc.T("hud.trouble.phone"), hud.Q<Label>("trouble-1").text);
            var root = panel.GetComponent<UIDocument>().rootVisualElement;
            var needle = root.Q("needle");
            float start = needle.style.left.value.value;
            yield return new WaitForSeconds(.1f);
            Assert.AreNotEqual(start, needle.style.left.value.value);
            game.SetPaused(true);
            float frozen = needle.style.left.value.value, clock = game.Flow.Elapsed;
            Press(keyboard.eKey); yield return null; yield return null;
            Release(keyboard.eKey); yield return null;
            Assert.AreEqual(frozen, needle.style.left.value.value);
            Assert.AreEqual(clock, game.Flow.Elapsed);
            Assert.AreEqual(0, panel.Hits);
            game.SetPaused(false);
            yield return null;
            Assert.IsTrue(panel.IsOpen);
        }

        [UnityTest]
        public IEnumerator SeatedCustomer_RealFKey_WalksOutAndIsDestroyed()
        {
            yield return Film();
            var c = audience[0];
            var player = who.GetComponentInParent<PlayerController>();
            player.TeleportTo(c.Seat.transform.position + Vector3.left * 1.3f, 0);
            player.LookAt(c.transform.position + Vector3.up * .85f);
            yield return null; yield return null;
            AssertSeatedTarget(c);
            Press(keyboard.fKey); yield return null; yield return null;
            Release(keyboard.fKey); yield return null;
            Assert.AreEqual(CustomerState.Leaving, c.State);
            var start = c.transform.position;
            // Standing up now takes the length of the StandUp clip before the walk starts.
            yield return new WaitForSeconds(.5f + c.GetComponent<CustomerVisual>().StandUpSeconds);
            Assert.Greater(Vector3.Distance(start, c.transform.position), .1f);
            yield return WaitUntil(() => c == null, 60, "ejected customer destroyed at exit");
        }

        [UnityTest]
        public IEnumerator MiddleSeat_WithNeighboursAndFullFrontRow_RayFromBehindAndAisle()
        {
            yield return Film(24);
            var c = audience.Single(x => x.Seat.Row == 1 && x.Seat.Column == 2);
            var player = who.GetComponentInParent<PlayerController>();
            Assert.AreEqual(6, audience.Count(x => x.Seat.Row == 0));
            Assert.IsTrue(audience.Any(x => x.Seat.Row == 1 && x.Seat.Column == 1));
            Assert.IsTrue(audience.Any(x => x.Seat.Row == 1 && x.Seat.Column == 3));
            // The row passage in front is the aisle; behind is the next row's passage.
            foreach (var offset in new[] { Vector3.back * 1.1f, Vector3.forward * 1.1f })
            {
                player.TeleportTo(c.Seat.transform.position + offset, 0);
                player.LookAt(c.transform.position + Vector3.up * .85f);
                yield return null; yield return null;
                AssertSeatedTarget(c);
            }
        }

        [UnityTest]
        public IEnumerator PhoneAndSpill_LoopsFollowSources_StopOnFixAndFilmEnd()
        {
            yield return Film(2);
            var hub = game.GetComponent<AudioHub>();
            runner.Start(ProblemType.Phone);
            var caller = Talker;
            Assert.AreEqual(1, hub.ActiveLoops(Sfx.PhoneChatter));
            var phone = hub.GetComponentsInChildren<AudioSource>().Single(s => s.clip == hub.Clip(Sfx.PhoneChatter));
            Assert.AreEqual(caller.transform.position, phone.transform.position);
            game.Config.WarnSuccessProbability = 0;
            caller.Warn();
            Assert.AreEqual(0, hub.ActiveLoops(Sfx.PhoneChatter));
            game.Flow.Tick(3);
            Assert.AreEqual(1, hub.ActiveLoops(Sfx.PhoneChatter));
            runner.Start(ProblemType.Spill);
            Assert.AreEqual(1, hub.ActiveLoops(Sfx.Grumble));
            Dirt.All.Single().Clean(2);
            Assert.AreEqual(0, hub.ActiveLoops(Sfx.Grumble));
            game.Flow.Tick(game.Config.FilmSeconds);
            Assert.AreEqual(0, hub.ActiveLoops(Sfx.PhoneChatter));
            Assert.AreEqual(0, hub.ActiveLoops(Sfx.ProjectorHum));
        }

        [UnityTest]
        public IEnumerator FilmEnd_ApplaudsOnlyWhenSeatedAverageReachesThreshold()
        {
            foreach (float mood in new[] { 59f, 60f })
            {
                yield return Film(2);
                // Suppress scheduled problems so this tests the film-end threshold.
                game.Config.FilmEdge = game.Config.FilmSeconds;
                foreach (var c in audience) c.Mood.Suffer(MoodReason.PhoneNearby, (c.Mood.Value - mood) / game.Config.SufferPerSecond);
                game.Flow.Tick(game.Config.FilmSeconds);
                var hub = game.GetComponent<AudioHub>();
                Assert.AreEqual(mood >= 60, hub.GetComponentsInChildren<AudioSource>().Any(s => s.clip == hub.Clip(Sfx.Applause)));
            }
        }
    }
}
