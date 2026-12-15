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
    public class SneakerTests : PlayTestBase
    {
        private CinemaGame game;
        private Customer normal, guest;
        private Sneaker sneaker;
        private CustomerSpawner Spawner => game.Spawner;
        private HallDoor Door => FilmSession.Instance.Door;

        private IEnumerator Open(int expected = 1)
        {
            yield return LoadCinema();
            game = CinemaGame.Instance;
            game.Seed = 17;
            game.Config.SneakerChance = 1;
            game.Config.CustomerCountVariation = 0; // capacity tests choose the exact paid audience
            game.Config.PopcornShare = 0;
            game.Config.BaseCustomers[1] = expected;
            game.Config.ProblemsPerFilm[1] = 0;
            Door.Interact(null);
            Assert.IsFalse(Spawner.Customers.Any(c => c.IsSneaker));
            Assert.AreEqual(new System.Random(17).Next(), game.Random.Next(), "tutorial should not consume a roll");
            foreach (var c in Spawner.Customers.ToArray()) c.Leave(false);
            Assert.IsTrue(game.Flow.TryStartFilm());
            game.Flow.Tick(game.Config.FilmSeconds + game.Config.CleanupSeconds);
            Assert.IsFalse(Door.IsOpen);
            yield return WaitUntil(() => Spawner.Customers.Count > 0, 3, "first paid arrival");
            normal = Spawner.Customers.Single();
        }

        private IEnumerator Admit()
        {
            Door.Interact(null);
            yield return WaitUntil(() => Spawner.Customers.Any(c => c.IsSneaker), 3, "safely spaced sneaker arrival");
            guest = Spawner.Customers.Single(c => c.IsSneaker);
            sneaker = guest.GetComponent<Sneaker>();
            Assert.IsNotNull(sneaker);
        }

        private IEnumerator SeatPair(bool sell = false, bool startFilm = true)
        {
            yield return Open();
            Assert.IsTrue(Spawner.TicketQueue.TryJoin(normal));
            Assert.IsTrue(normal.GetComponent<NavMeshAgent>().Warp(Spawner.Layout.TicketQueue[0].position));
            Assert.IsTrue(normal.TryGiveTicket());
            game.Ledger.SellTicket();
            yield return Admit();
            if (sell) sneaker.SellTicketAtDoor();
            foreach (var c in new[] { normal, guest })
                Assert.IsTrue(c.GetComponent<NavMeshAgent>().Warp(c.Seat.StandPoint.position));
            yield return WaitUntil(() => Spawner.Seats.Seated.Count() == 2, 5, "both seated");
            if (startFilm) Assert.IsTrue(game.Flow.TryStartFilm());
        }

        [UnityTest]
        public IEnumerator SeatedSneaker_BoxOffice_CanEjectImmediatelyButCannotWarn()
        {
            yield return SeatPair(startFilm: false);
            Assert.AreEqual(DayPhase.BoxOffice, game.Flow.Phase);
            Assert.AreEqual("", guest.PromptKey(null));
            Assert.AreEqual("prompt.eject", guest.AltPromptKey(null));
            Assert.AreEqual("", normal.PromptKey(null));
            Assert.AreEqual("", normal.AltPromptKey(null));
            string message = "";
            game.MessageShown += key => message = key;
            guest.Warn();
            normal.Warn();
            normal.Eject();
            Assert.AreEqual("", message);
            Assert.AreEqual(CustomerState.Seated, normal.State);
            var seat = guest.Seat;
            guest.AltInteract(null);
            Assert.AreEqual("msg.sneaker_caught", message);
            Assert.AreEqual(CustomerState.Leaving, guest.State);
            Assert.IsTrue(guest.GetComponent<NavMeshAgent>().enabled, "no random stand-up delay");
            Assert.IsFalse(seat.Occupied);
            Assert.Zero(game.Review.Count);
            Assert.AreEqual(10, game.Ledger.TicketIncome);
        }

        [UnityTest]
        public IEnumerator EjectedSneaker_CoveringArmsFadeDuringStandUp()
        {
            yield return SeatPair();
            yield return WaitUntil(() => guest.GetComponent<CustomerVisual>().Playing == "SitIdle", 6, "seated pose");
            game.Config.SneakerBlendSeconds = 1;
            Aim();
            var weight = typeof(Sneaker).GetField("blend", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            yield return WaitUntil(() => (float)weight.GetValue(sneaker) >= .99f, 2, "fully covering face");
            guest.Eject();
            Assert.IsTrue(guest.GetComponent<NavMeshAgent>().enabled);
            Assert.IsFalse(sneaker.HidesFace);
            yield return null;
            float fading = (float)weight.GetValue(sneaker);
            Assert.That(fading, Is.GreaterThan(0).And.LessThan(1), "cover pose fades while standing up");
            yield return WaitUntil(() => (float)weight.GetValue(sneaker) == 0, 2, "arms fully released");
        }

        [UnityTest]
        public IEnumerator Sneaker_WalksFromEntranceThroughOpenDoorToSeat_WithoutWarp()
        {
            yield return Open();
            // Disable the fallback beyond this test's deadline; keep real walking speed and route.
            game.Config.CustomerWarpSeconds = 101;
            yield return Admit();
            Assert.That(Vector3.Distance(guest.transform.position, Spawner.Layout.Entrance.position), Is.LessThan(.1f));
            Assert.IsTrue(Door.IsOpen);
            var agent = guest.GetComponent<NavMeshAgent>();
            Vector3 previous = guest.transform.position;
            float doorZ = Door.transform.position.z;
            var box = Door.GetComponent<BoxCollider>();
            float doorMinX = Door.transform.position.x;
            float doorWidth = box.size.x * Door.transform.lossyScale.x;
            bool crossed = false;
            float end = Time.realtimeSinceStartup + 100;
            while (guest.State != CustomerState.Seated)
            {
                Assert.Less(Time.realtimeSinceStartup, end, "entrance-to-seat route timed out");
                yield return null;
                Vector3 current = guest.transform.position;
                if (guest.State == CustomerState.GoingToSeat)
                {
                    // Agents spawned on the same entrance point push each other apart (about .3 m) in their first frame.
                    if (Vector3.Distance(previous, Spawner.Layout.Entrance.position) > .5f)
                        Assert.LessOrEqual(Vector3.Distance(previous, current), agent.speed * Time.deltaTime + .1f, "route must not teleport");
                    if (previous.z < doorZ && current.z >= doorZ)
                    {
                        float x = Mathf.Lerp(previous.x, current.x, (doorZ - previous.z) / (current.z - previous.z));
                        Assert.That(x, Is.InRange(doorMinX, doorMinX + doorWidth), "cross through the doorway");
                        crossed = true;
                    }
                }
                previous = current;
            }
            Assert.IsTrue(crossed, "walked through the open hall door");
            Assert.IsTrue(guest.Seat.Occupied);
            Assert.AreEqual(DayPhase.BoxOffice, game.Flow.Phase);
        }

        [UnityTest]
        public IEnumerator AtMostOnePerSession_AndNoneOnDay1Session0()
        {
            yield return Open();
            yield return Admit();
            Door.Close();
            Door.Interact(null);
            Assert.AreEqual(1, Spawner.Customers.Count(c => c.IsSneaker));
            Assert.AreEqual(1, Spawner.SessionCount);
            Assert.Zero(Spawner.RemainingToSpawn);
            Assert.IsFalse(guest.transform.Find("Icons/Ticket").gameObject.activeSelf);
            Assert.AreEqual(CustomerState.GoingToSeat, guest.State);
            Assert.AreEqual(game.Config.CustomerWalkSpeed / 2, guest.GetComponent<NavMeshAgent>().speed);
            yield return WaitUntil(() => guest.GetComponent<CustomerVisual>().Playing == "Sneak", 6, "sneaking");
        }

        [UnityTest]
        public IEnumerator FullHouse_NoSneaker()
        {
            yield return Open(24);
            Assert.AreEqual(23, Spawner.RemainingToSpawn);
            Door.Interact(null);
            Assert.IsFalse(Spawner.Customers.Any(c => c.IsSneaker));
        }

        [UnityTest]
        public IEnumerator CaughtBeforeSeat_PaysTenAndActsNormal()
        {
            yield return Open();
            yield return Admit();
            var seat = guest.Seat;
            Assert.AreEqual("prompt.sell_at_door", guest.PromptKey(null));
            guest.Interact(null);
            sneaker.SellTicketAtDoor();
            Assert.AreEqual(10, game.Ledger.TicketIncome);
            Assert.IsFalse(guest.IsSneaker);
            Assert.IsTrue(guest.HasTicket);
            Assert.AreSame(seat, guest.Seat);
            Assert.AreEqual("", guest.PromptKey(null));
            Assert.AreEqual(game.Config.CustomerWalkSpeed, guest.GetComponent<NavMeshAgent>().speed);
            Assert.Zero(Spawner.TicketQueue.Count + Spawner.PopcornQueue.Count);
        }

        private static Transform Bone(Customer c, string name) =>
            c.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);

        private Light Aim()
        {
            var tool = Tool(ToolType.Flashlight);
            Assert.IsTrue(Object.FindFirstObjectByType<Hand>().TryTake(tool));
            // These occlusion/cone tests place the beam explicitly rather than drive the camera and arm animation.
            tool.enabled = false;
            HeldTool.All.Add(tool); // disabling only stops the camera follow; the lamp itself must stay known to the sneaker
            var beam = tool.GetComponentInChildren<Light>();
            var head = Bone(guest, "Head").position;
            beam.transform.position = head + guest.transform.forward * 2 + Vector3.up * .5f;
            beam.transform.LookAt(head);
            Physics.SyncTransforms();
            return beam;
        }

        [UnityTest]
        public IEnumerator FlashlightOnSneaker_HidesFace_NormalCustomerDoesNot()
        {
            yield return SeatPair();
            Assert.AreEqual("hint.sneaker", Hud.HintFor(game));
            Assert.IsFalse(sneaker.HidesFace);
            yield return WaitUntil(() => guest.GetComponent<CustomerVisual>().Playing == "SitIdle", 6, "seated pose");
            var beam = Aim();
            yield return WaitUntil(() => sneaker.HidesFace, 2, "covering face");
            var head = Bone(guest, "Head");
            var hand = Bone(guest, "LeftHand");
            yield return WaitUntil(() => Vector3.Distance(hand.position, head.position) < .25f, 2, "hand at face");
            var visual = guest.GetComponent<CustomerVisual>();
            for (int body = 0; body < 6; body++)
            {
                visual.SelectBody(body);
                yield return null;
                Assert.Less(Vector3.Distance(hand.position, head.position), .25f, visual.ActiveBody.name + " face cover");
                Assert.IsTrue(sneaker.HidesFace);
            }
            Assert.IsNull(normal.GetComponent<Sneaker>());
            Assert.IsFalse(guest.GetComponent<PhoneTalk>().IsTalking);
            beam.enabled = false;
            Assert.IsTrue(sneaker.HidesFace);
            yield return WaitUntil(() => !sneaker.HidesFace, 3, "lowering hands");
        }

        [UnityTest]
        public IEnumerator FlashlightBlockedByWall_DoesNotReveal()
        {
            yield return SeatPair();
            yield return WaitUntil(() => guest.GetComponent<CustomerVisual>().Playing == "SitIdle", 6, "seated pose");
            var beam = Aim();
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = Vector3.Lerp(beam.transform.position, Bone(guest, "Head").position, .5f);
            wall.transform.localScale = new Vector3(2, 3, .1f);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Assert.IsFalse(sneaker.HidesFace);
            Object.Destroy(wall);
            yield return WaitUntil(() => sneaker.HidesFace, 2, "clear beam");
        }

        [UnityTest]
        public IEnumerator Flashlight_OutsideRangeOrCone_DoesNotReveal()
        {
            yield return SeatPair();
            yield return WaitUntil(() => guest.GetComponent<CustomerVisual>().Playing == "SitIdle", 6, "seated pose");
            var beam = Aim();
            var origin = beam.transform.position;
            beam.transform.position -= beam.transform.forward * 7;
            yield return null;
            yield return null;
            Assert.IsFalse(sneaker.HidesFace);
            beam.transform.position = origin;
            beam.transform.Rotate(0, 20, 0);
            yield return null;
            yield return null;
            Assert.IsFalse(sneaker.HidesFace);
            beam.transform.LookAt(Bone(guest, "Head").position);
            yield return WaitUntil(() => sneaker.HidesFace, 2, "back inside beam");
        }

        [UnityTest]
        public IEnumerator EjectSneaker_NoReviewNoRefund()
        {
            yield return SeatPair();
            float mood = normal.Mood.Value;
            string message = "";
            game.MessageShown += key => message = key;
            Assert.AreEqual("prompt.warn", guest.PromptKey(null));
            Assert.AreEqual("prompt.eject", guest.AltPromptKey(null));
            guest.Interact(null);
            Assert.AreEqual("msg.warned_innocent", message);
            guest.AltInteract(null);
            Assert.AreEqual("msg.sneaker_caught", message);
            Assert.AreEqual("", Hud.HintFor(game));
            Assert.AreEqual(CustomerState.Leaving, guest.State);
            Assert.AreEqual(10, game.Ledger.TicketIncome);
            Assert.AreEqual(mood, normal.Mood.Value);
            Assert.Zero(game.Review.Count);
            game.Flow.Tick(game.Config.FilmSeconds);
            Assert.Zero(game.Ledger.Sneakers);
        }

        [UnityTest]
        public IEnumerator Sneaker_NotCountedInActiveProblems()
        {
            yield return SeatPair();
            var problems = FilmSession.Instance.Problems;
            Assert.Zero(problems.ActiveCount);
            problems.Start(ProblemType.Spill);
            Assert.AreEqual(1, problems.ActiveCount);
            normal.Leave(false);
            problems.Start(ProblemType.Phone);
            problems.Start(ProblemType.Spill);
            Assert.Zero(problems.ActiveCount);
            Assert.IsFalse(guest.GetComponent<PhoneTalk>().IsTalking);
        }

        [UnityTest]
        public IEnumerator Sneaker_NeverInReviewsOrAverages()
        {
            yield return SeatPair();
            guest.Mood.ForceOneStar(MoodReason.QueueTooLong);
            sneaker.SellTicketAtDoor();
            game.Flow.Tick(game.Config.FilmSeconds);
            Assert.AreEqual(10, game.Ledger.TicketIncome);
            Assert.AreEqual(1, game.Review.Count);
            Assert.AreEqual(normal.Mood.Stars, game.Review.Average);
            Assert.AreEqual(1, game.Review.PickComments(3, game.Random).Count);
        }

        [UnityTest]
        public IEnumerator SneakerLeavesWithOthersAtFilmEnd()
        {
            yield return SeatPair();
            var seat = guest.Seat;
            game.Flow.Tick(game.Config.FilmSeconds);
            Assert.AreEqual(CustomerState.Leaving, normal.State);
            Assert.AreEqual(CustomerState.Leaving, guest.State);
            Assert.IsFalse(seat.Occupied);
            Assert.AreEqual(1, game.Ledger.Sneakers);
            var panel = Object.FindFirstObjectByType<DayEndPanel>();
            var root = panel.GetComponent<UIDocument>().rootVisualElement;
            panel.View.Apply(new DayEndRecord { Sneakers = game.Ledger.Sneakers });
            Assert.AreEqual("1", root.Q<Label>("v-sneakers").text);
            Assert.IsFalse(root.Q("row-sneakers").ClassListContains("hidden"));
            panel.View.Apply(new DayEndRecord());
            Assert.IsTrue(root.Q("row-sneakers").ClassListContains("hidden"));
        }

        [UnityTest]
        public IEnumerator SneakerHint_OnlyOnFirstUnpaidSeating()
        {
            yield return SeatPair();
            Assert.AreEqual("hint.sneaker", Hud.HintFor(game));
            game.Flow.Tick(game.Config.FilmSeconds + game.Config.CleanupSeconds);
            yield return Admit();
            Assert.IsTrue(guest.GetComponent<NavMeshAgent>().Warp(guest.Seat.StandPoint.position));
            yield return WaitUntil(() => guest.State == CustomerState.Seated, 5, "next guest seated");
            Assert.AreEqual("", Hud.HintFor(game));
        }

        [UnityTest]
        public IEnumerator SoldAtDoor_ReviewsNormally()
        {
            yield return SeatPair(true);
            Assert.AreEqual("", Hud.HintFor(game));
            game.Flow.Tick(game.Config.FilmSeconds);
            Assert.AreEqual(2, game.Review.Count);
            Assert.AreEqual(20, game.Ledger.TicketIncome);
            Assert.Zero(game.Ledger.Sneakers);
        }
    }
}
