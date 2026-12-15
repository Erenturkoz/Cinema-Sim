using System.Collections;
using System.Linq;
using Cinema.Core;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Utils;
using Object = UnityEngine.Object;

namespace Cinema.Tests.PlayMode
{
    public class SessionTests : PlayTestBase
    {
        private CinemaGame game;
        private CustomerSpawner spawner;
        private Interactor who;
        private HallDoor door;
        private Cinema.Game.Projector projector;
        private PopcornMachine machine;
        private LightSwitch lights;

        private IEnumerator Open(int count = 1, float share = 1, float spawnWindow = 0)
        {
            void Configure(Scene scene, LoadSceneMode mode)
            {
                game = CinemaGame.Instance;
                game.Seed = 17;
                game.Config.BaseCustomers = new[] { count, count, count };
                game.Config.PopcornShare = share;
                game.Config.PatienceSeconds = 600;
                game.Config.SpawnWindowSeconds = spawnWindow;
            }
            SceneManager.sceneLoaded += Configure;
            try { yield return LoadCinema(); }
            finally { SceneManager.sceneLoaded -= Configure; }
            spawner = game.Spawner;
            who = Object.FindFirstObjectByType<Interactor>();
            door = Object.FindFirstObjectByType<HallDoor>();
            projector = Object.FindFirstObjectByType<Cinema.Game.Projector>();
            machine = Object.FindFirstObjectByType<PopcornMachine>();
            lights = Object.FindFirstObjectByType<LightSwitch>();
            Time.timeScale = 5;
        }

        [TearDown]
        public override void TearDown() { Time.timeScale = 1; base.TearDown(); }

        private IEnumerator Ticket()
        {
            yield return WaitUntil(() => spawner.TicketQueue.FrontReady && spawner.TicketQueue.Front.Seat != null, 30, "ticket customer with held seat");
            var customer = spawner.TicketQueue.Front;
            Assert.AreEqual(TicketSaleResult.Sold, spawner.Desk.TrySell(customer.Seat));
            yield return WaitUntil(() => customer.HasTicket, 5, "ticket sold automatically");
        }

        private Bucket TakeBucket()
        {
            Object.FindFirstObjectByType<BucketStack>().Interact(who);
            Assert.AreEqual(ToolType.Bucket, who.Hand.Held);
            return who.Hand.Current.GetComponent<Bucket>();
        }

        private void Fill() => machine.HoldUse(who, game.Config.PopcornFillSeconds);

        private static Light[] HallLights() => GameObject.Find("HallLights").GetComponentsInChildren<Light>();
        private static Light[] FoyerLights() => GameObject.Find("FoyerLights").GetComponentsInChildren<Light>();
        private static Color ScreenColor() =>
            Object.FindFirstObjectByType<FilmScreen>().transform.Find("Visual/Surface").GetComponent<Renderer>().material.GetColor("_BaseColor");
        private static void AssertColor(Color expected, Color actual) =>
            Assert.That(actual, Is.EqualTo(expected).Using(new ColorEqualityComparer(.01f)));
        private static readonly Color IdleColor = new Color(.12f, .12f, .14f);

        [UnityTest]
        public IEnumerator FullBucketToCustomer_AddsSixAndMood()
        {
            yield return Open(); yield return Ticket();
            yield return WaitUntil(() => spawner.PopcornQueue.FrontReady, 30, "popcorn customer");
            var customer = spawner.PopcornQueue.Front;
            float mood = customer.Mood.Value;
            TakeBucket(); Fill();
            var arms = who.Hand.GetComponent<PlayerArms>();
            machine.Interact(who);
            Assert.IsTrue(customer.HasPopcorn);
            Assert.AreEqual(mood + 10, customer.Mood.Value);
            Assert.AreEqual(6, game.Ledger.PopcornIncome);
            Assert.AreEqual(game.Config.DailyCost + 1, game.Ledger.Expenses);
            Assert.AreEqual(ToolType.None, who.Hand.Held);
            Assert.AreEqual(CustomerState.WaitingDoor, customer.State);
            Assert.IsFalse(customer.TryGivePopcorn());
            machine.Interact(who);
            Assert.AreEqual(6, game.Ledger.PopcornIncome);
            yield return WaitUntil(() => arms.Playing == "GiveBucket", 1, "handover clip");
            yield return WaitUntil(() => arms.Animator.GetComponentsInChildren<Transform>(true).All(t => t.name != "SoldBucketVisual"), 2, "handover visual released");
            Assert.AreEqual(6, game.Ledger.PopcornIncome, "animation cannot sell a second bucket");
        }

        [UnityTest]
        public IEnumerator Overflow_SpawnsDirtAndKeepsBucket()
        {
            yield return Open(); var bucket = TakeBucket();
            machine.HoldUse(who, 10);
            machine.HoldUse(who, 10);
            Assert.AreEqual(1, Dirt.All.Count);
            Assert.IsFalse(Dirt.All[0].InHall);
            Assert.AreSame(bucket.gameObject, who.Hand.Current.gameObject);
            Assert.IsTrue(bucket.Fill.IsFull);
            Assert.AreEqual(game.Config.DailyCost + 1, game.Ledger.Expenses);
        }

        [UnityTest]
        public IEnumerator Bucket_NotFull_KeepsFillWhenDropped()
        {
            yield return Open(); var bucket = TakeBucket();
            machine.HoldUse(who, 1);
            float fill = bucket.Fill.Fill;
            who.Hand.Drop(); yield return null;
            Assert.IsNotNull(bucket);
            Assert.AreEqual(fill, bucket.Fill.Fill);
            Assert.AreEqual(ToolType.None, who.Hand.Held);
            Assert.AreEqual(game.Config.DailyCost, game.Ledger.Expenses);
            Assert.IsNotNull(TakeBucket());
        }

        [UnityTest]
        public IEnumerator FullBucket_CanBePickedUp_AndSoldNextSession()
        {
            yield return Open(); var bucket = TakeBucket(); Fill();
            var tool = who.Hand.Current;
            who.Hand.Drop(); yield return null;
            Assert.IsNotNull(bucket);
            Assert.IsTrue(who.Hand.TryTake(tool));
            who.Hand.Drop();
            door.Interact(who); Assert.IsTrue(projector.TryStart());
            game.Flow.Tick(game.Config.FilmSeconds + game.Config.CleanupSeconds);
            yield return null;
            Assert.IsNotNull(bucket);
            Assert.AreEqual("prompt.take_full_bucket", tool.PromptKey(who));
            Assert.IsTrue(who.Hand.TryTake(tool));
            yield return Ticket();
            yield return WaitUntil(() => spawner.PopcornQueue.FrontReady, 30, "next session popcorn customer");
            machine.Interact(who);
            Assert.AreEqual(game.Config.PopcornPrice, game.Ledger.PopcornIncome);
            Assert.AreEqual(game.Config.DailyCost + game.Config.BucketCost, game.Ledger.Expenses);
            yield return null;
            Assert.IsTrue(bucket == null);
        }

        [UnityTest]
        public IEnumerator Buckets_ClearAtSummary_IncludingHeldBucket()
        {
            yield return Open();
            // One short session exercises the end-of-day event, without simulating a day.
            game.Config.BaseCustomers = new[] { 1 };
            var loose = TakeBucket(); Fill(); who.Hand.Drop();
            var held = TakeBucket();
            door.Interact(who); Assert.IsTrue(projector.TryStart());
            machine.HoldUse(who, game.Config.PopcornFillSeconds / 2);
            Assert.Greater(held.Fill.Fill, 0);
            game.Flow.Tick(game.Config.FilmSeconds);
            machine.HoldUse(who, game.Config.PopcornFillSeconds / 2);
            Assert.IsTrue(held.Fill.IsFull);
            game.Flow.Tick(game.Config.CleanupSeconds);
            Assert.AreEqual(DayPhase.Summary, game.Flow.Phase);
            yield return null;
            Assert.IsTrue(loose == null && held == null);
            Assert.AreEqual(ToolType.None, who.Hand.Held);
        }

        [UnityTest]
        public IEnumerator BucketStack_RefusesAtWorldCap_WithMessage()
        {
            yield return Open();
            for (int i = 0; i < game.Config.MaxWorldBuckets; i++)
            {
                var bucket = TakeBucket();
                bucket.GetComponent<HeldTool>().DropAt(new Vector3(22 + i * .4f, 0, 12), 0);
            }
            string message = null;
            game.MessageShown += key => message = key;
            Object.FindFirstObjectByType<BucketStack>().Interact(who);
            Assert.AreEqual(ToolType.None, who.Hand.Held);
            Assert.AreEqual("msg.bucket_limit", message);
            Assert.AreEqual(game.Config.MaxWorldBuckets, HeldTool.All.Count(t => t.GetComponent<Bucket>() != null));
        }

        [UnityTest]
        public IEnumerator ProjectorStart_WithClosedDoor_IsRefusedWithMessage()
        {
            yield return Open(); string message = null;
            game.MessageShown += key => message = key;
            Assert.IsFalse(projector.TryStart());
            Assert.AreEqual("msg.open_door_first", message);
            Assert.AreEqual(DayPhase.BoxOffice, game.Flow.Phase);
            door.Interact(who);
            Assert.IsTrue(projector.TryStart());
            Assert.IsFalse(projector.TryStart());
        }

        [UnityTest]
        public IEnumerator FilmStart_TicketQueueLeaves_PopcornQueueGoesInWithoutPopcorn()
        {
            yield return Open(12); yield return Ticket();
            var popcorn = spawner.Customers.Single(c => c.HasTicket);
            float popcornMood = popcorn.Mood.Value;
            var tickets = spawner.Customers.Where(c => !c.HasTicket).ToArray();
            Assert.IsTrue(tickets.Any(c => c.State == CustomerState.Entering));
            spawner.Desk.Interact(who);
            Assert.IsTrue(Object.FindFirstObjectByType<TicketPanel>().IsOpen);
            door.Interact(who); projector.TryStart();
            Assert.IsFalse(spawner.Desk.IsPrinting);
            Assert.IsFalse(Object.FindFirstObjectByType<TicketPanel>().IsOpen);
            Assert.AreEqual(CustomerState.GoingToSeat, popcorn.State);
            Assert.IsFalse(popcorn.HasPopcorn);
            Assert.AreEqual(popcornMood - 15, popcorn.Mood.Value);
            Assert.IsNull(spawner.PopcornQueue.Front);
            Assert.AreEqual(0, spawner.TicketQueue.Count + spawner.TicketQueue.WaitingCount);
            foreach (var customer in tickets)
            {
                Assert.AreEqual(CustomerState.Leaving, customer.State);
                Assert.AreEqual(1, customer.Mood.Stars);
                Assert.AreEqual(MoodReason.QueueTooLong, customer.Mood.StrongestReason);
            }
            Assert.AreEqual(tickets.Length, game.Review.Count);
            int total = spawner.Customers.Count;
            yield return null;
            Assert.LessOrEqual(spawner.Customers.Count, total);
        }

        [UnityTest]
        public IEnumerator FilmLateTick_LowersMoodOfSeatedOnly()
        {
            yield return Open(2, 0); yield return Ticket();
            var seated = spawner.Customers.Single(c => c.HasTicket);
            door.Interact(who);
            yield return WaitUntil(() => seated.State == CustomerState.Seated, 45, "seated");
            var other = spawner.Customers.Single(c => !c.HasTicket);
            float before = seated.Mood.Value, otherBefore = other.Mood.Value;
            game.Flow.Tick(game.Config.BoxOfficeSeconds + game.Config.FilmLateStep - game.Flow.Elapsed + .01f);
            Assert.AreEqual(before - 3, seated.Mood.Value);
            Assert.AreEqual(otherBefore, other.Mood.Value);
        }

        [UnityTest]
        public IEnumerator SeatedWithDirtInHall_GetsDirtyHallOnce()
        {
            yield return Open(1, 0); yield return Ticket();
            var customer = spawner.Customers.Single();
            var dirt = Dirt.Spawn(customer.Seat.StandPoint.position);
            Assert.IsTrue(dirt.InHall);
            float mood = customer.Mood.Value;
            door.Interact(who);
            yield return WaitUntil(() => customer.State == CustomerState.Seated, 45, "sitting in dirty hall");
            Assert.AreEqual(mood - 10, customer.Mood.Value);
            yield return null; yield return null;
            Assert.AreEqual(mood - 10, customer.Mood.Value);
        }

        [UnityTest]
        public IEnumerator FilmEnd_EveryoneReviewsOnceAndLeaves()
        {
            yield return Open(3, 0);
            for (int i = 0; i < 3; i++) yield return Ticket();
            var customers = spawner.Customers.ToArray();
            door.Interact(who);
            yield return WaitUntil(() => customers.Any(c => c.State == CustomerState.Seated), 45, "first seated");
            Assert.IsTrue(projector.TryStart());
            game.Flow.Tick(game.Config.FilmSeconds);
            Assert.AreEqual(3, game.Review.Count);
            foreach (var customer in customers)
            {
                Assert.AreEqual(CustomerState.Leaving, customer.State);
                Assert.IsNull(customer.Seat);
                customer.Leave(true);
            }
            Assert.AreEqual(3, game.Review.Count);
            Assert.IsFalse(lights.On);
            AssertColor(IdleColor, ScreenColor());
            Assert.IsTrue(HallLights().All(l => !l.enabled));
            lights.Interact(who); Assert.IsTrue(lights.On);
            Assert.IsTrue(HallLights().All(l => l.enabled));
            yield return WaitUntil(() => customers.All(c => c == null), 60, "seated customers walked out and were destroyed");
            Assert.AreEqual(0, spawner.Customers.Count(c => c.State == CustomerState.Seated));
        }

        [UnityTest]
        public IEnumerator CleanupDirt_StaysIntoNextSession()
        {
            yield return Open();
            var dirt = Dirt.Spawn(spawner.Layout.ActiveSeats[0].StandPoint.position);
            door.Interact(who); projector.TryStart();
            game.Flow.Tick(game.Config.FilmSeconds + game.Config.CleanupSeconds);
            Assert.Contains(dirt, Dirt.All.ToArray());
            Assert.IsNull(dirt.GetComponent<NavMeshObstacle>());
            Assert.AreEqual(GameLayers.ToolIndex, dirt.gameObject.layer);
            Assert.IsTrue(who.Hand.TryTake(Tool(ToolType.Mop)));
            dirt.HoldUse(who, 1);
            Assert.Less(dirt.transform.Find("Visual").localScale.x, 1);
            Assert.Contains(dirt, Dirt.All.ToArray());
            dirt.HoldUse(who, 1); yield return null;
            Assert.IsTrue(dirt == null);
            Assert.AreEqual(0, Dirt.All.Count);
        }

        [UnityTest]
        public IEnumerator CustomerArrivingAfterDoorOpened_GoesStraightIn()
        {
            yield return Open(1, 0); door.Interact(who); yield return Ticket();
            Assert.AreEqual(CustomerState.GoingToSeat, spawner.Customers.Single().State);
        }

        [UnityTest]
        public IEnumerator SecondSession_StartsWithClosedDoorAndNewCustomers()
        {
            yield return Open(1, 0); yield return Ticket();
            int id = spawner.Customers.Single().Id;
            door.Interact(who); projector.TryStart();
            game.Flow.Tick(game.Config.FilmSeconds + game.Config.CleanupSeconds);
            Assert.IsFalse(door.IsOpen);
            Assert.IsTrue(door.GetComponent<Collider>().enabled);
            Assert.AreEqual(DayPhase.BoxOffice, game.Flow.Phase);
            Assert.AreEqual(1, game.Flow.Session);
            Assert.IsTrue(spawner.Customers.Any(c => c.Id > id && c.State == CustomerState.Entering));
        }

        [UnityTest]
        public IEnumerator Lights_RefuseDuringFilm_AndProjectorBreakBlacksScreen()
        {
            yield return Open(); string message = null;
            game.MessageShown += key => message = key;
            Assert.AreEqual(4, HallLights().Length);
            Assert.IsTrue(HallLights().All(l => l.enabled));
            AssertColor(IdleColor, ScreenColor());
            door.Interact(who); projector.TryStart();
            Assert.IsFalse(lights.On);
            Assert.IsTrue(HallLights().All(l => !l.enabled), "hall lights go out when the film starts");
            Assert.IsTrue(FoyerLights().Length > 0 && FoyerLights().All(l => l.enabled), "foyer lights stay on");
            var surface = Object.FindFirstObjectByType<FilmScreen>().transform.Find("Visual/Surface").GetComponent<Renderer>();
            var material = surface.material;
            AssertColor(Color.white, ScreenColor());
            AssertColor(Color.white, material.GetColor("_EmissionColor"));
            var film = material.GetTexture("_BaseMap") as Texture2D;
            Assert.IsNotNull(film, "working screen must display a film texture");
            Assert.AreSame(film, material.GetTexture("_EmissionMap"));
            Assert.IsTrue(film.GetPixels32().Any(p => p.r > 0 || p.g > 0 || p.b > 0),
                "working screen must contain lit pixels, not just a white material tint");
            lights.Interact(who);
            Assert.IsFalse(lights.On);
            Assert.IsTrue(HallLights().All(l => !l.enabled));
            Assert.AreEqual("msg.film_running", message);
            projector.Break();
            Assert.IsTrue(projector.IsBroken);
            AssertColor(Color.black, surface.material.GetColor("_BaseColor"));
            AssertColor(Color.black, material.GetColor("_EmissionColor"));
            Assert.IsTrue(film.GetPixels32().All(p => p.r == 0 && p.g == 0 && p.b == 0),
                "broken screen must also black out the film texture");
            game.Flow.Tick(game.Config.FilmSeconds);
            Assert.AreEqual(DayPhase.Cleanup, game.Flow.Phase);
            Assert.IsTrue(FoyerLights().All(l => l.enabled));
        }

        [UnityTest]
        public IEnumerator PopcornPastExpiry_NeverSellsOrConsumesBucket()
        {
            yield return Open(); yield return Ticket();
            game.Config.PatienceSeconds = 2;
            yield return WaitUntil(() => spawner.PopcornQueue.FrontReady && spawner.PopcornQueue.Front.JoinedAt > 0, 30, "popcorn ready");
            var customer = spawner.PopcornQueue.Front;
            customer.enabled = false;
            TakeBucket(); Fill();
            float joined = customer.JoinedAt;
            yield return WaitUntil(() => Time.time - joined > 3, 5, "expired popcorn patience");
            machine.Interact(who);
            Assert.AreEqual(0, game.Ledger.PopcornIncome);
            Assert.AreEqual(ToolType.Bucket, who.Hand.Held);
            Assert.IsFalse(customer.HasPopcorn);
            Assert.AreEqual(CustomerState.WaitingDoor, customer.State);
        }

        [UnityTest]
        public IEnumerator EverySecondSeatedPopcornCustomer_LeavesDirtAtStandPoint()
        {
            yield return Open(4);
            for (int i = 0; i < 4; i++)
            {
                yield return Ticket();
                yield return WaitUntil(() => spawner.PopcornQueue.FrontReady, 30, "popcorn ready");
                TakeBucket(); Fill();
                spawner.PopcornQueue.Front.Interact(who);
            }
            var customers = spawner.Customers.ToArray();
            // Every second customer is counted in arrival order; their seats are random.
            var points = customers.Select(c => c.Seat.StandPoint.position).ToArray();
            door.Interact(who);
            yield return WaitUntil(() => customers.All(c => c.State == CustomerState.Seated), 45, "all seated");
            projector.TryStart(); game.Flow.Tick(game.Config.FilmSeconds);
            Assert.AreEqual(2, Dirt.All.Count);
            Assert.IsTrue(Dirt.All.All(d => d.InHall));
            foreach (int index in new[] { 1, 3 })
                Assert.IsTrue(Dirt.All.Any(d => Vector3.Distance(d.transform.position, points[index]) < .25f));
            Assert.AreEqual(4, game.Review.Count);
            Assert.AreEqual(24, game.Ledger.PopcornIncome);
        }

        [UnityTest]
        public IEnumerator FilmEnd_StillWalkingToSeat_ReviewsAndLeavesWithoutDirt()
        {
            yield return Open(); yield return Ticket();
            var customer = spawner.Customers.Single();
            yield return WaitUntil(() => spawner.PopcornQueue.FrontReady, 30, "popcorn ready");
            TakeBucket(); Fill(); machine.Interact(who);
            door.Interact(who);
            Assert.AreEqual(CustomerState.GoingToSeat, customer.State);
            projector.TryStart(); game.Flow.Tick(game.Config.FilmSeconds);
            Assert.AreEqual(CustomerState.Leaving, customer.State);
            Assert.AreEqual(1, game.Review.Count);
            Assert.IsNull(customer.Seat);
            Assert.AreEqual(0, Dirt.All.Count);
        }

        [UnityTest]
        public IEnumerator HoldingMouse_FillsLookedAtMachine_AndPauseStopsProgress()
        {
            yield return Open(); var bucket = TakeBucket();
            var player = who.GetComponentInParent<PlayerController>();
            player.TeleportTo(spawner.Layout.PopcornStand.position, 180);
            player.LookAt(machine.transform.position + new Vector3(.65f, 1.75f, 0));
            yield return null;
            Assert.AreEqual("prompt.fill", who.UsePromptKey);
            Press(mouse.leftButton);
            yield return WaitUntil(() => bucket.Fill.Fill > .1f, 5, "hold fills bucket");
            Assert.AreEqual("PourBucket", who.Hand.GetComponent<PlayerArms>().Playing);
            game.SetPaused(true); float fill = bucket.Fill.Fill;
            yield return null; yield return null;
            Assert.AreEqual(fill, bucket.Fill.Fill);
            Release(mouse.leftButton); game.SetPaused(false);
            yield return null; yield return null;
            Press(mouse.leftButton);
            yield return WaitUntil(() => bucket.Fill.IsFull, 5, "full bucket");
            Release(mouse.leftButton); yield return null; yield return null;
            fill = bucket.Fill.Fill;
            yield return null; yield return null;
            Assert.AreEqual(fill, bucket.Fill.Fill);
            Assert.AreEqual(game.Config.DailyCost + 1, game.Ledger.Expenses);
        }

        [UnityTest]
        public IEnumerator Dirt_RequiresMop_AndStaticListsResetOnSceneLoad()
        {
            yield return Open();
            var dirt = Dirt.Spawn(spawner.Layout.ActiveSeats[0].StandPoint.position);
            Assert.AreEqual("prompt.need_mop", dirt.UseKey(who));
            dirt.HoldUse(who, 3);
            Assert.Contains(dirt, Dirt.All.ToArray());
            var bucket = TakeBucket(); Fill(); who.Hand.Drop();
            yield return Open();
            Assert.AreEqual(0, Dirt.All.Count);
            Assert.IsFalse(HeldTool.All.Any(t => t == null || t.GetComponent<Bucket>() != null));
            Assert.IsTrue(dirt == null && bucket == null);
        }

        [UnityTest]
        public IEnumerator DoorSwing_StopsDuringPause_AndFinishesInHalfSecond()
        {
            yield return Open(); Time.timeScale = 1;
            Quaternion closed = door.transform.localRotation;
            float openedAt = Time.time;
            door.Interact(who);
            Assert.IsFalse(door.GetComponent<Collider>().enabled);
            game.SetPaused(true);
            yield return null; yield return null;
            Assert.AreEqual(closed, door.transform.localRotation);
            game.SetPaused(false);
            yield return WaitUntil(() => Quaternion.Angle(closed, door.transform.localRotation) >= 89.9f, 2, "door swung open");
            Assert.IsTrue(door.IsOpen);
            float took = Time.time - openedAt; // game time: the paused frames add nothing
            Assert.GreaterOrEqual(took, game.Config.DoorSwingSeconds - .01f);
            Assert.LessOrEqual(took, game.Config.DoorSwingSeconds + .25f);
        }

        [UnityTest]
        public IEnumerator FilmStart_StopsFutureArrivals_AndDeskCannotPrint()
        {
            yield return Open(6, 1, 60);
            int lastId = spawner.Customers.Max(c => c.Id);
            door.Interact(who); projector.TryStart();
            spawner.Desk.Interact(who);
            Assert.AreEqual("", spawner.Desk.PromptKey(who));
            float start = Time.time;
            Time.timeScale = 20;
            yield return WaitUntil(() => Time.time - start > 65, 20, "spawn window passed during film");
            Assert.IsTrue(spawner.Customers.All(c => c.Id <= lastId));
            Assert.IsFalse(spawner.Desk.IsPrinting);
            Assert.IsFalse(Object.FindFirstObjectByType<TicketPanel>().IsOpen);
        }

        [UnityTest]
        public IEnumerator UncleanedDirt_StaysUntilSummary_AndIsGoneNextMorning()
        {
            yield return Open();
            var dirt = Dirt.Spawn(spawner.Layout.ActiveSeats[0].StandPoint.position);
            for (int session = 0; session < 3; session++)
            {
                door.Interact(who); Assert.IsTrue(projector.TryStart());
                game.Flow.Tick(game.Config.FilmSeconds + game.Config.CleanupSeconds);
                Assert.Contains(dirt, Dirt.All.ToArray(), "dirt stays between sessions");
            }
            Assert.AreEqual(DayPhase.Summary, game.Flow.Phase);
            game.Flow.StartNextDay();
            Assert.AreEqual(2, game.Flow.Day);
            Assert.IsEmpty(Dirt.All, "night cleaning");
        }

        [UnityTest]
        public IEnumerator DirtSpawn_VariesYawAndOffsetWithinJitter()
        {
            yield return Open();
            Vector3 point = spawner.Layout.ActiveSeats[0].StandPoint.position;
            var spawned = Enumerable.Range(0, 8).Select(_ => Dirt.Spawn(point)).ToArray();
            foreach (var dirt in spawned)
            {
                Vector3 offset = dirt.transform.position - point; offset.y = 0;
                Assert.LessOrEqual(offset.magnitude, game.Config.DirtSpawnJitter + .001f);
            }
            Assert.Greater(spawned.Select(d => Mathf.Round(d.transform.position.x * 1000)).Distinct().Count(), 1, "offsets differ");
            Assert.Greater(spawned.Select(d => Mathf.Round(d.transform.eulerAngles.y)).Distinct().Count(), 1, "yaws differ");
            Assert.IsTrue(spawned.All(d => d.InHall), "InHall is judged at the requested point, not the jittered one");
        }

        [UnityTest]
        public IEnumerator PopcornPrompts_FullBucketHasNoFillPrompt_FrontCustomerAsksForBucket()
        {
            yield return Open(); yield return Ticket();
            yield return WaitUntil(() => spawner.PopcornQueue.FrontReady, 30, "popcorn customer");
            var customer = spawner.PopcornQueue.Front;
            Assert.AreEqual("prompt.need_bucket", customer.PromptKey(who));
            var bucket = TakeBucket();
            Assert.AreEqual("", customer.PromptKey(who), "an unfilled bucket has nothing to give yet");
            Assert.AreEqual("prompt.fill", machine.UseKey(who));
            Fill();
            Assert.AreEqual("", machine.UseKey(who), "holding still overflows, so no fill prompt");
            Assert.AreEqual("prompt.give_popcorn", customer.PromptKey(who));
        }

        [UnityTest]
        public IEnumerator UnreachableBucket_IsConsumedOnPhaseChange_ReachableOneStays()
        {
            yield return Open();
            TakeBucket(); Fill(); var lost = who.Hand.Current; who.Hand.Drop(); yield return null;
            TakeBucket(); Fill(); var kept = who.Hand.Current; who.Hand.Drop(); yield return null;
            Assert.IsNotNull(lost); Assert.IsNotNull(kept);
            lost.transform.position = new Vector3(-40, 1, -40); // far outside the NavMesh
            door.Interact(who); Assert.IsTrue(projector.TryStart());
            yield return null;
            Assert.IsTrue(lost == null, "unreachable bucket is gone, not sent to the bucket stack");
            Assert.IsTrue(kept != null, "a reachable bucket stays");
            Assert.IsTrue(HeldTool.All.All(t => t != null));
        }

        [UnityTest]
        public IEnumerator DoorClose_WhilePlayerStandsInDoorway_KeepsColliderOffUntilTheyLeave()
        {
            yield return Open();
            var player = who.GetComponentInParent<PlayerController>();
            var collider = door.GetComponent<Collider>();
            door.Interact(who);
            player.TeleportTo(door.transform.TransformPoint(new Vector3(.6f, 0, 0)), 0);
            door.Close();
            Assert.IsFalse(door.IsOpen);
            Assert.IsFalse(collider.enabled, "no collider on top of the player");
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsFalse(collider.enabled);
            player.TeleportTo(spawner.Layout.BoxOfficeStand.position, 180);
            yield return WaitUntil(() => collider.enabled, 2, "door turns solid after the player leaves");
            Assert.IsFalse(door.IsOpen);
        }

        [UnityTest]
        public IEnumerator MopAimedAtDirt_HoldingMouseCleansIt()
        {
            yield return Open();
            var player = who.GetComponentInParent<PlayerController>();
            player.TeleportTo(spawner.Layout.FoyerSpots[12].position, 0);
            var dirt = Dirt.Spawn(player.transform.position + player.transform.forward * 1.4f);
            Assert.IsTrue(who.Hand.TryTake(Tool(ToolType.Mop)));
            player.LookAt(dirt.transform.position);
            yield return null;
            Assert.AreEqual("prompt.clean", who.UsePromptKey);
            Press(mouse.leftButton);
            yield return WaitUntil(() => dirt == null, 10, "mopped the dirt away");
            Release(mouse.leftButton);
            Assert.AreEqual(0, Dirt.All.Count);
        }
    }
}
