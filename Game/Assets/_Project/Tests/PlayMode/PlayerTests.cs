using System;
using System.Collections;
using System.Linq;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Cinema.Tests.PlayMode
{
    public class PlayerTests : InputTestFixture
    {
        private Keyboard keyboard;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        [TearDown]
        public override void TearDown()
        {
            base.TearDown();
        }

        private static IEnumerator LoadCinema()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Cinema", LoadSceneMode.Single);
            Assert.IsNotNull(load, "Scene 'Cinema' is not in the build list. Run GreyboxBuilder.Build.");
            float end = Time.realtimeSinceStartup + 20f;
            while (!load.isDone)
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail("Scene did not load in 20 s");
                yield return null;
            }
            yield return null;
            yield return null;
        }

        private static IEnumerator WaitUntil(Func<bool> condition, float seconds, string what)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Timed out after {seconds} s waiting for: {what}");
                yield return null;
            }
        }

        private static HeldTool Tool(ToolType type) => HeldTool.All.First(t => t.Type == type);

        private static float PathLength(Vector3 from, Vector3 to, out NavMeshPathStatus status)
        {
            Assert.IsTrue(NavMesh.SamplePosition(from, out NavMeshHit a, 1f, NavMesh.AllAreas), $"Start {from} is off the NavMesh");
            Assert.IsTrue(NavMesh.SamplePosition(to, out NavMeshHit b, 1f, NavMesh.AllAreas), $"End {to} is off the NavMesh");
            var path = new NavMeshPath();
            NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
            status = path.status;
            float length = 0;
            for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return length;
        }

        [UnityTest]
        public IEnumerator Player_WalksForward_ChangesPosition()
        {
            yield return LoadCinema();
            var player = Object.FindFirstObjectByType<PlayerController>();
            player.TeleportTo(new Vector3(8f, 0f, 12.5f), 90f);
            yield return null;
            Vector3 start = player.transform.position;

            Press(keyboard.wKey);
            float t0 = Time.time;
            yield return WaitUntil(() => Time.time - t0 >= 1f, 15f, "one second of game time");
            Release(keyboard.wKey);
            yield return null;

            float forward = Vector3.Dot(player.transform.position - start, player.transform.forward);
            Assert.Greater(forward, 2.5f, "Player should walk about 3.5 m in a second");
            Assert.Less(forward, 4.5f);
            Assert.AreEqual(start.y, player.transform.position.y, 0.1f, "Player should stay on the floor");
        }

        [UnityTest]
        public IEnumerator Hand_SecondTool_IsRefused()
        {
            yield return LoadCinema();
            var hand = Object.FindFirstObjectByType<Hand>();
            HeldTool mop = Tool(ToolType.Mop), flashlight = Tool(ToolType.Flashlight);

            Assert.IsTrue(hand.TryTake(mop));
            Assert.IsFalse(hand.TryTake(flashlight), "Second tool must be refused");
            Assert.AreEqual(ToolType.Mop, hand.Held);
            Assert.IsFalse(flashlight.IsHeld);

            hand.Drop();
            Assert.AreEqual(ToolType.None, hand.Held);
            Assert.IsTrue(hand.TryTake(flashlight), "Hand is free after Drop");
            Assert.IsTrue(flashlight.GetComponentInChildren<Light>().enabled, "Flashlight is on while held");
            hand.Drop();
            Assert.IsFalse(flashlight.GetComponentInChildren<Light>().enabled, "Flashlight is off when dropped");
        }

        [UnityTest]
        public IEnumerator DroppedTool_DoesNotBlockNavMeshAgents()
        {
            yield return LoadCinema();
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            HeldTool mop = Tool(ToolType.Mop);
            Assert.AreEqual(GameLayers.ToolIndex, mop.gameObject.layer);
            Assert.IsTrue(Physics.GetIgnoreLayerCollision(GameLayers.ToolIndex, GameLayers.CustomerIndex), "Tools must not collide with customers");
            Assert.IsNull(mop.GetComponentInChildren<NavMeshObstacle>());

            Vector3 start = layout.BoxOfficeStand.position;
            Vector3 goal = layout.Seats.Last().StandPoint.position;
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(start, goal, NavMesh.AllAreas, path));
            Vector3 middle = path.corners[path.corners.Length / 2];
            mop.DropAt(middle, 0f);

            var go = new GameObject("TestCustomer") { layer = GameLayers.CustomerIndex };
            go.transform.position = start;
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.height = 1.7f; capsule.radius = 0.3f; capsule.center = new Vector3(0, 0.85f, 0);
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f; agent.height = 1.7f; agent.speed = 5.5f; agent.acceleration = 40f;
            Assert.IsTrue(agent.Warp(start));
            agent.SetDestination(goal);

            yield return WaitUntil(() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f, 25f, "agent reaches the seat past the dropped mop");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, agent.pathStatus);
            Assert.Less(Vector3.Distance(go.transform.position, goal), 0.6f);
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator ToolBelowFloor_ReturnsHome()
        {
            yield return LoadCinema();
            HeldTool flashlight = Tool(ToolType.Flashlight);
            Vector3 home = flashlight.HomePosition;
            flashlight.DropAt(new Vector3(8f, -5f, 12f), 0f);
            yield return null;
            yield return null;
            Assert.IsFalse(flashlight.IsHeld);
            Assert.Less(Vector3.Distance(flashlight.transform.position, home), 0.01f, "Tool below y -2 goes back to its shelf");
        }

        [UnityTest]
        public IEnumerator Tools_OutOfReach_ReturnHomeOnPhaseChange()
        {
            yield return LoadCinema();
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            HeldTool mop = Tool(ToolType.Mop), flashlight = Tool(ToolType.Flashlight);
            Vector3 mopHome = mop.HomePosition;
            Vector3 nearby = layout.BoxOfficeStand.position + new Vector3(1.5f, 0, 0);
            mop.DropAt(new Vector3(60f, 0f, 60f), 0f);
            flashlight.DropAt(nearby, 0f);

            Assert.IsTrue(CinemaGame.Instance.Flow.TryStartFilm());
            yield return null;

            Assert.Less(Vector3.Distance(mop.transform.position, mopHome), 0.01f, "Unreachable mop goes home on phase change");
            Assert.Less(Vector3.Distance(flashlight.transform.position, nearby), 0.01f, "Reachable flashlight stays where it was dropped");
        }

        [UnityTest]
        public IEnumerator BoxOfficeToFarSeat_RunsIn7To9Seconds()
        {
            yield return LoadCinema();
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            Assert.AreEqual(24, layout.Seats.Length);
            float runSpeed = CinemaGame.Instance.Config.RunSpeed;
            float farthest = 0;
            foreach (Seat seat in layout.Seats)
            {
                float length = PathLength(layout.BoxOfficeStand.position, seat.StandPoint.position, out NavMeshPathStatus status);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, status, $"Seat r{seat.Row} c{seat.Column} is unreachable");
                farthest = Mathf.Max(farthest, length);
            }
            float seconds = farthest / runSpeed;
            Debug.Log($"[Cinema] Farthest seat path {farthest:F1} m = {seconds:F2} s at {runSpeed} m/s");
            Assert.That(seconds, Is.InRange(7f, 9f), $"Run to farthest seat takes {seconds:F2} s ({farthest:F1} m)");
        }

        [UnityTest]
        public IEnumerator Markers_AreReachableFromEntrance()
        {
            yield return LoadCinema();
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            Assert.GreaterOrEqual(layout.TicketQueue.Length, 8);
            Assert.GreaterOrEqual(layout.PopcornQueue.Length, 8);
            Assert.GreaterOrEqual(layout.FoyerSpots.Length, 24);

            var targets = layout.TicketQueue.Concat(layout.PopcornQueue).Concat(layout.FoyerSpots)
                .Concat(new[] { layout.Exit, layout.HallDoorWait, layout.BoxOfficeStand, layout.PopcornStand }).ToList();
            foreach (Transform marker in targets)
            {
                PathLength(layout.Entrance.position, marker.position, out NavMeshPathStatus status);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, status, $"{marker.name} unreachable from the entrance");
            }
            foreach (Seat seat in layout.Seats)
            {
                PathLength(layout.Entrance.position, seat.StandPoint.position, out NavMeshPathStatus status);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, status, $"{seat.name} unreachable from the entrance");
                PathLength(seat.StandPoint.position, layout.Exit.position, out status);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, status, $"Exit unreachable from {seat.name}");
            }
        }
    }
}
