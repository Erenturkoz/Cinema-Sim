using System.Collections;
using System.Linq;
using Cinema.Core;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Projector = Cinema.Game.Projector;

namespace Cinema.Tests.PlayMode
{
    /// <summary>The delivered models in the running game: animation follows the customer, sitting, phone and ticket.</summary>
    public class ModelTests : PlayTestBase
    {
        private CinemaGame game;
        private CustomerSpawner spawner;

        [TearDown]
        public override void TearDown()
        {
            Time.timeScale = 1;
            base.TearDown();
        }

        private IEnumerator Open(int count, float spawnWindow = 2, float popcornShare = 0, float patience = 60)
        {
            void Configure(Scene scene, LoadSceneMode mode)
            {
                game = CinemaGame.Instance;
                game.Seed = 17;
                game.Config.BaseCustomers = new[] { count, count, count };
                game.Config.PopcornShare = popcornShare;
                game.Config.SpawnWindowSeconds = spawnWindow;
                game.Config.PatienceSeconds = patience;
                game.Config.PhoneResumeMinSeconds = game.Config.PhoneResumeMaxSeconds = 2;
            }
            SceneManager.sceneLoaded += Configure;
            try { yield return LoadCinema(); }
            finally { SceneManager.sceneLoaded -= Configure; }
            spawner = game.Spawner;
        }

        /// <summary>Sits one customer by the same steps the problem tests use, with the hall door open.</summary>
        private IEnumerator SitOne(Customer c)
        {
            FilmSession.Instance.Door.Interact(Object.FindFirstObjectByType<Interactor>());
            Assert.IsTrue(spawner.TicketQueue.TryJoin(c));
            var agent = c.GetComponent<NavMeshAgent>();
            Assert.IsTrue(agent.Warp(spawner.Layout.TicketQueue[0].position));
            Assert.IsTrue(c.TryGiveTicket());
            game.Ledger.SellTicket();
            Assert.IsTrue(agent.Warp(c.Seat.StandPoint.position));
            yield return WaitUntil(() => c.State == CustomerState.Seated, 5, "customer seated");
        }

        /// <summary>The state the Animator is really in (or crossfading into), not the name CustomerVisual believes it asked for.</summary>
        private static bool InState(Animator animator, string state) =>
            animator.GetCurrentAnimatorStateInfo(0).IsName(state) ||
            (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName(state));

        [UnityTest]
        public IEnumerator ProjectorBreak_ScaredFaceThenAngry_NoBucketRequired()
        {
            yield return Open(1, 0);
            var c = spawner.Customers.Single();
            yield return SitOne(c);
            var look = c.GetComponent<CustomerVisual>();
            yield return WaitUntil(() => look.Playing == "SitIdle", 5, "settled");
            var projector = Object.FindFirstObjectByType<Projector>();
            Assert.IsTrue(projector.TryStart());
            projector.Break();
            yield return WaitUntil(() => look.Playing == "ScaredSit", 1, "scared on break");
            int surprised = look.ActiveBody.sharedMesh.GetBlendShapeIndex("Surprised");
            yield return WaitUntil(() => look.ActiveBody.GetBlendShapeWeight(surprised) >= 99, 1, "surprised expression blends");
            int angry = look.ActiveBody.sharedMesh.GetBlendShapeIndex("Angry");
            yield return WaitUntil(() => look.ActiveBody.GetBlendShapeWeight(angry) >= 99, 4, "angry after prolonged break");
            Assert.Less(look.ActiveBody.GetBlendShapeWeight(surprised), 1);
        }

        [UnityTest]
        public IEnumerator TicketTake_ContactAtPointSix_WalkResumesWithinRemainingClip()
        {
            yield return Open(1, 0);
            var c = spawner.Customers.Single();
            var look = c.GetComponent<CustomerVisual>();
            yield return WaitUntil(() => spawner.TicketQueue.FrontReady, 30, "ready for Take");
            float started = Time.time;
            Assert.IsTrue(c.TryGiveTicket());
            Assert.IsTrue(c.HasTicket, "gameplay accepts immediately");
            Assert.AreEqual("Take", look.Playing);
            Transform ticket = look.Animator.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Ticket");
            yield return new WaitForSeconds(.3f);
            Assert.IsFalse(ticket.gameObject.activeSelf);
            yield return WaitUntil(() => ticket.gameObject.activeSelf, 1, "ticket in hand at contact");
            Assert.GreaterOrEqual(Time.time - started, .6f);
            Assert.AreEqual("RightHandSlot", ticket.parent.name);
            yield return WaitUntil(() => look.Playing != "Take", 2, "Take finishes");
            Assert.LessOrEqual(Time.time - started, game.Config.CustomerTakeSeconds + .2f);
        }

        [UnityTest]
        public IEnumerator Customer_PlaysWalkWhenMovingAndIdleInQueue()
        {
            yield return Open(1, 0);
            var c = spawner.Customers.Single();
            var look = c.GetComponent<CustomerVisual>();
            Assert.IsNotNull(look, "customer prefab has no CustomerVisual");
            yield return WaitUntil(() => look.Playing == "Walk", 10, "Walk while moving to the queue");
            yield return WaitUntil(() => InState(look.Animator, "Walk"), 2, "Animator in the Walk state");
            yield return null;
            Assert.AreEqual(Mathf.Clamp(c.GetComponent<NavMeshAgent>().velocity.magnitude / CustomerVisual.WalkClipSpeed, .4f, 3f),
                look.Animator.speed, 0.6f, "walk speed follows real speed");
            yield return WaitUntil(() => spawner.TicketQueue.FrontReady, 30, "customer at the desk");
            yield return WaitUntil(() => look.Playing == "Idle", 5, "Idle while standing in the queue");
            yield return WaitUntil(() => InState(look.Animator, "Idle"), 2, "Animator in the Idle state");
            Assert.AreEqual(1f, look.Animator.speed, 0.001f);
        }

        [UnityTest]
        public IEnumerator Customer_AngryInQueue_AnimatorReachesAngry()
        {
            yield return Open(1, 0, patience: 30);
            Time.timeScale = 3;
            // the game resets the time scale while loading
            var c = spawner.Customers.Single();
            var look = c.GetComponent<CustomerVisual>();
            yield return WaitUntil(() => c.IsAngry && look.Playing == "IdleImpatient", 40, "impatient in queue");
            yield return WaitUntil(() => InState(look.Animator, "IdleImpatient"), 2, "impatient Animator state");
        }

        [UnityTest]
        public IEnumerator Customer_SameSeedGivesSameLooks()
        {
            var runs = new string[2][];
            for (int run = 0; run < 2; run++)
            {
                yield return Open(8, 0);
                yield return WaitUntil(() => spawner.RemainingToSpawn == 0, 15, "all seeded looks spawned");
                runs[run] = spawner.Customers.Select(c => c.GetComponent<CustomerVisual>().Look.name).ToArray();
            }
            Assert.AreEqual(8, runs[0].Length);
            CollectionAssert.AreEqual(runs[0], runs[1], "same seed, same looks in the same order");
        }

        [UnityTest]
        public IEnumerator Customer_SitsThenEats_BucketInHandThenOnLap()
        {
            yield return Open(1, 0, popcornShare: 1);
            var c = spawner.Customers.Single();
            var look = c.GetComponent<CustomerVisual>();
            FilmSession.Instance.Door.Interact(Object.FindFirstObjectByType<Interactor>());
            var agent = c.GetComponent<NavMeshAgent>();
            Assert.IsTrue(spawner.TicketQueue.TryJoin(c));
            Assert.IsTrue(agent.Warp(spawner.Layout.TicketQueue[0].position));
            Assert.IsTrue(c.TryGiveTicket());
            game.Ledger.SellTicket();
            Assert.AreEqual(CustomerState.PopcornQueue, c.State);
            Assert.IsTrue(agent.Warp(spawner.Layout.PopcornQueue[0].position));
            yield return WaitUntil(() => c.TryGivePopcorn(), 5, "popcorn handed over");
            Assert.IsTrue(c.HasPopcorn);

            // Standing: the bucket is in the left hand slot.
            yield return WaitUntil(() => look.Bucket.gameObject.activeSelf, 2, "bucket shown");
            yield return null; // the hands place the bucket in LateUpdate, after this coroutine's first look
            Assert.AreSame(c.transform, look.Bucket.parent);
            Transform left = look.Animator.GetComponentsInChildren<Transform>().Single(t => t.name == "LeftHandSlot");
            Transform right = look.Animator.GetComponentsInChildren<Transform>().Single(t => t.name == "RightHandSlot");
            Assert.Less(Vector3.Distance(look.Bucket.position, (left.position + right.position) / 2 - Vector3.up * .13f), .03f);

            yield return WaitUntil(() => c.State == CustomerState.GoingToSeat, 5, "sent to the seat");
            Assert.IsTrue(agent.Warp(c.Seat.StandPoint.position));
            yield return WaitUntil(() => c.State == CustomerState.Seated, 5, "customer seated");
            yield return WaitUntil(() => look.Playing == "Sit", 3, "Sit clip requested");
            yield return WaitUntil(() => InState(look.Animator, "Sit"), 2, "Animator in the Sit state");

            // Seated: the bucket moves to the lap, scaled down, and the customer eats from it.
            yield return WaitUntil(() => look.Playing == "Eat", 20, "Eat clip requested");
            yield return WaitUntil(() => InState(look.Animator, "Eat"), 2, "Animator in the Eat state");
            Assert.AreSame(c.transform, look.Bucket.parent, "bucket on the lap");
            Assert.AreEqual(new Vector3(0, .525f, -.05f), look.Bucket.localPosition);
            Assert.AreEqual(.75f, look.Bucket.localScale.x, 0.001f);
            Assert.IsTrue(look.Bucket.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Customer_EjectedDuringSitDown_DoesNotSnap()
        {
            yield return Open(1, 0);
            game.Config.CustomerStandDelayMaxSeconds = 0;
            var c = spawner.Customers.Single();
            Time.timeScale = .15f;
            yield return SitOne(c);
            Transform visual = c.transform.Find("Visual");
            Assert.Greater(visual.localPosition.magnitude, .05f, "still sliding onto the seat");
            Vector3 before = visual.position;
            c.Leave(true);
            Assert.Less(Vector3.Distance(visual.position, before), .05f, "the body stays where it was drawn");
        }

        [UnityTest]
        public IEnumerator Bucket_ContentFollowsFillAmountExactly()
        {
            yield return Open(1, 0);
            var who = Object.FindFirstObjectByType<Interactor>();
            Object.FindFirstObjectByType<BucketStack>().Interact(who);
            var bucket = who.Hand.Current.GetComponent<Bucket>();
            Transform content = bucket.transform.Find("Visual/Content");
            Assert.IsNotNull(content, "bucket has a Content");
            Assert.IsFalse(content.gameObject.activeSelf, "empty bucket shows no popcorn");
            foreach (float seconds in new[] { .6f, .9f, 3f })
            {
                bucket.Pour(seconds);
                float fill = Mathf.Clamp01(bucket.Fill.Fill);
                Assert.IsTrue(content.gameObject.activeSelf);
                Assert.AreEqual(.236f, content.localScale.x, 1e-4f);
                Assert.AreEqual(.22f * fill, content.localScale.y, 1e-4f, "height follows the fill");
                Assert.AreEqual(.02f + .22f * fill * .5f, content.localPosition.y, 1e-4f, "bottom stays on the bucket floor");
            }
        }

        [UnityTest]
        public IEnumerator Projector_ReelsSpinWhileFilmRuns_AndStopWhenBroken()
        {
            yield return Open(1, 0);
            var projector = Object.FindFirstObjectByType<Projector>();
            Assert.AreEqual(2, projector.Reels.Length, "two reels");
            Quaternion r0 = projector.Reels[0].localRotation;
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(0f, Quaternion.Angle(r0, projector.Reels[0].localRotation), .01f, "still before the film");

            FilmSession.Instance.Door.Interact(Object.FindFirstObjectByType<Interactor>());
            Assert.IsTrue(projector.TryStart());
            r0 = projector.Reels[0].localRotation;
            Quaternion r1 = projector.Reels[1].localRotation;
            yield return new WaitForSeconds(.3f);
            Assert.Greater(Quaternion.Angle(r0, projector.Reels[0].localRotation), 10f, "reel A spins");
            Assert.Greater(Quaternion.Angle(r1, projector.Reels[1].localRotation), 10f, "reel B spins");

            Object.FindFirstObjectByType<ProblemRunner>().Start(ProblemType.Projector);
            Assert.IsTrue(projector.IsBroken);
            yield return null;
            r0 = projector.Reels[0].localRotation;
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(0f, Quaternion.Angle(r0, projector.Reels[0].localRotation), .01f, "stopped while broken");
        }

        [UnityTest]
        public IEnumerator Customer_LooksAreChosenFromTheSeededRandom()
        {
            yield return Open(8, 0);
            yield return WaitUntil(() => spawner.RemainingToSpawn == 0, 15, "all looks spawned");
            var looks = spawner.Customers.Select(c => c.GetComponent<CustomerVisual>().Look).ToArray();
            Assert.IsTrue(looks.All(l => l != null));
            Assert.Greater(looks.Distinct().Count(), 1, "eight customers should not all look alike");
            Assert.LessOrEqual(looks.Distinct().Count(), 10);
        }

        [UnityTest]
        public IEnumerator SeatedCustomer_HipsRestOnSeat()
        {
            yield return Open(1, 0);
            var c = spawner.Customers.Single();
            yield return SitOne(c);
            var look = c.GetComponent<CustomerVisual>();
            look.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // bones are only posed when seen; this test reads them
            yield return WaitUntil(() => look.Playing == "SitIdle", 5, "sit animation finished");
            yield return new WaitForSeconds(0.3f);
            Transform hips = look.Animator.GetBoneTransform(HumanBodyBones.Hips);
            Assert.IsNotNull(hips, "avatar has no Hips");
            Vector3 toSeat = hips.position - c.Seat.transform.position;
            float horizontal = new Vector2(toSeat.x, toSeat.z).magnitude;
            // Cushion top is 0.35 m; the hip joint sits about 0.14 m above it.
            Assert.AreEqual(0.49f, toSeat.y, 0.10f, $"hip height above the seat origin ({toSeat})");
            Assert.AreEqual(0f, horizontal, 0.10f, $"hip distance from the seat centre ({toSeat})");
        }

        [UnityTest]
        public IEnumerator PhoneIsInHandWhileTalking()
        {
            yield return Open(1, 0);
            var c = spawner.Customers.Single();
            yield return SitOne(c);
            var projector = Object.FindFirstObjectByType<Projector>();
            Assert.IsTrue(projector.TryStart());
            var look = c.GetComponent<CustomerVisual>();
            var phone = c.GetComponent<PhoneTalk>();
            look.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // bones are only posed when seen; this test reads them
            Object.FindFirstObjectByType<ProblemRunner>().Start(ProblemType.Phone);
            Assert.IsTrue(phone.IsTalking);
            Transform hand = look.Animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform screen = c.transform.GetComponentsInChildren<Transform>(true).First(t => t.name == "Phone");
            Assert.IsTrue(screen.IsChildOf(hand), "the phone hangs on the right hand");
            Assert.IsTrue(screen.gameObject.activeInHierarchy);
            yield return WaitUntil(() => look.Playing == "PhoneSit", 5, "PhoneSit while talking");
            Assert.Less(Vector3.Distance(screen.position, hand.position), 0.25f);
        }

        [UnityTest]
        public IEnumerator Ticket_SlidesDuringPrintAndHidesWhenTaken()
        {
            yield return Open(1, 0);
            Time.timeScale = 5;
            var desk = spawner.Desk;
            Transform ticket = desk.transform.Find("Visual/Ticket");
            Assert.IsNotNull(ticket, "desk model has no Ticket");
            yield return null;
            Assert.IsFalse(ticket.gameObject.activeSelf);
            Time.timeScale = 1;
            game.Config.TicketPrintSeconds = 1;
            yield return WaitUntil(() => spawner.TicketQueue.FrontReady && spawner.TicketQueue.Front.Seat != null, 35, "front request");
            var customer = spawner.TicketQueue.Front;
            desk.TrySell(customer.Seat);
            yield return WaitUntil(() => ticket.gameObject.activeSelf, 3, "ticket sliding during print");
            Assert.IsTrue(desk.IsPrinting);
            float firstY = ticket.localPosition.y;
            yield return null;
            Assert.GreaterOrEqual(ticket.localPosition.y, firstY);
            yield return WaitUntil(() => customer.HasTicket, 3, "ticket taken");
            Assert.IsFalse(ticket.gameObject.activeSelf);
            }

        [UnityTest]
        public IEnumerator FilmEnd_SeatedCustomerStandsWithStagger_AndExitsBeforeNextSession()
        {
            yield return Open(1, 0);
            var c = spawner.Customers.Single();
            yield return SitOne(c);
            var look = c.GetComponent<CustomerVisual>();
            yield return WaitUntil(() => look.Playing == "SitIdle", 5, "settled in seat");
            Assert.AreEqual(1.5f, game.Config.CustomerStandDelayMaxSeconds);
            Assert.IsTrue(Object.FindFirstObjectByType<Projector>().TryStart());
            game.Flow.Tick(game.Config.FilmSeconds);
            Assert.AreEqual(DayPhase.Cleanup, game.Flow.Phase);
            yield return WaitUntil(() => look.Playing == "StandUp", game.Config.CustomerStandDelayMaxSeconds + .5f, "StandUp at normal film end");
            var stand = c.transform.position;
            yield return new WaitForSeconds(look.StandUpSeconds * .5f);
            Assert.Less(Vector3.Distance(c.transform.position, stand), .2f, "walk waits for StandUp");
            yield return WaitUntil(() => c == null, game.Config.CleanupSeconds - 3, "customer leaves building during cleanup");
            game.Flow.Tick(game.Config.CleanupSeconds);
            Assert.AreEqual(DayPhase.BoxOffice, game.Flow.Phase);
        }

        [UnityTest]
        public IEnumerator NextSession_RemovesDeparturesEvenIfStandDelayHasNotFinished()
        {
            yield return Open(1, 0);
            var c = spawner.Customers.Single();
            yield return SitOne(c);
            game.Config.CustomerStandDelayMaxSeconds = 100;
            Assert.IsTrue(Object.FindFirstObjectByType<Projector>().TryStart());
            game.Flow.Tick(game.Config.FilmSeconds);
            game.Flow.Tick(game.Config.CleanupSeconds);
            Assert.IsFalse(spawner.Customers.Contains(c));
            Assert.IsFalse(c.gameObject.activeInHierarchy);
            yield return null;
            Assert.IsTrue(c == null, "cleared customers cannot resume a deferred stand coroutine");
        }

        [UnityTest]
        public IEnumerator Customer_StandUpDelaysWalkingByAtMostItsLength()
        {
            yield return Open(1, 0);
            game.Config.CustomerStandDelayMaxSeconds = 0;
            var customers = spawner.Customers.ToArray();
            yield return SitOne(customers[0]);
            var a = customers[0];
            float length = a.GetComponent<CustomerVisual>().StandUpSeconds;
            Assert.Greater(length, 0.5f);
            Assert.LessOrEqual(length, 1.2f);
            Vector3 stand = a.Seat.StandPoint.position;
            a.Leave(true);
            yield return new WaitForSeconds(length * 0.5f);
            Assert.Less(Vector3.Distance(a.transform.position, stand), 0.2f, "still standing up");
            yield return WaitUntil(() => Vector3.Distance(a.transform.position, stand) > 0.5f, length + 2, "walks off after standing up");
        }
    }
}
