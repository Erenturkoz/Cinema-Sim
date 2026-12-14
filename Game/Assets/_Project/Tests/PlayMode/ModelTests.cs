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

        private IEnumerator Open(int count, float spawnWindow = 2)
        {
            void Configure(Scene scene, LoadSceneMode mode)
            {
                game = CinemaGame.Instance;
                game.Seed = 17;
                game.Config.BaseCustomers = new[] { count, count, count };
                game.Config.PopcornShare = 0;
                game.Config.SpawnWindowSeconds = spawnWindow;
                game.Config.PatienceSeconds = 60;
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

        [UnityTest]
        public IEnumerator Customer_PlaysWalkWhenMovingAndIdleInQueue()
        {
            yield return Open(1, 0);
            var c = spawner.Customers.Single();
            var look = c.GetComponent<CustomerVisual>();
            Assert.IsNotNull(look, "customer prefab has no CustomerVisual");
            yield return WaitUntil(() => look.Playing == "Walk", 10, "Walk while moving to the queue");
            yield return null;
            Assert.AreEqual(Mathf.Clamp(c.GetComponent<NavMeshAgent>().velocity.magnitude / CustomerVisual.WalkClipSpeed, .4f, 3f),
                look.Animator.speed, 0.6f, "walk speed follows real speed");
            yield return WaitUntil(() => spawner.TicketQueue.FrontReady, 30, "customer at the desk");
            yield return WaitUntil(() => look.Playing == "Idle", 5, "Idle while standing in the queue");
            Assert.AreEqual(1f, look.Animator.speed, 0.001f);
        }

        [UnityTest]
        public IEnumerator Customer_LooksAreChosenFromTheSeededRandom()
        {
            yield return Open(8, 0);
            var looks = spawner.Customers.Select(c => c.GetComponent<CustomerVisual>().Look).ToArray();
            Assert.IsTrue(looks.All(l => l != null));
            Assert.Greater(looks.Distinct().Count(), 1, "eight customers should not all look alike");
            Assert.Less(looks.Distinct().Count(), 6);
        }

        [UnityTest]
        public IEnumerator SeatedCustomer_HipsRestOnSeat()
        {
            yield return Open(1, 0);
            var c = spawner.Customers.Single();
            yield return SitOne(c);
            var look = c.GetComponent<CustomerVisual>();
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
        public IEnumerator Ticket_VisibleOnlyWhenPrinted()
        {
            yield return Open(1, 0);
            Time.timeScale = 5;
            var desk = spawner.Desk;
            Transform ticket = desk.transform.Find("Visual/Ticket");
            Assert.IsNotNull(ticket, "desk model has no Ticket");
            yield return null;
            Assert.IsFalse(ticket.gameObject.activeSelf);
            desk.Interact(null);
            Assert.IsFalse(desk.Printed);
            yield return null;
            Assert.IsFalse(ticket.gameObject.activeSelf, "hidden while printing");
            yield return WaitUntil(() => desk.Printed, 5, "printed ticket");
            yield return null;
            Assert.IsTrue(ticket.gameObject.activeSelf);
            yield return WaitUntil(() => ticket.localPosition.y > 1.21f, 3, "ticket slid out");
            Assert.AreEqual(1.215f, ticket.localPosition.y, 0.01f);
            desk.DiscardPrinted();
            yield return null;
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
