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
    public class PlayerTests : PlayTestBase
    {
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
            Vector3 goal = layout.ActiveSeats.Last().StandPoint.position;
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
            Assert.AreEqual(24, layout.ActiveSeats.Length);
            float runSpeed = CinemaGame.Instance.Config.RunSpeed;
            float farthest = 0;
            foreach (Seat seat in layout.ActiveSeats)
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
            foreach (Transform slot in layout.TicketQueue.Concat(layout.PopcornQueue).Concat(layout.FoyerSpots))
            {
                PathLength(slot.position, layout.Exit.position, out NavMeshPathStatus status);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, status, $"Exit unreachable from {slot.name}");
                Assert.IsFalse(Physics.CheckCapsule(slot.position + Vector3.up * 0.4f, slot.position + Vector3.up * 1.4f, 0.3f,
                    ~(1 << GameLayers.PlayerIndex), QueryTriggerInteraction.Ignore), $"{slot.name} is blocked by dressing");
            }
            foreach (Seat seat in layout.ActiveSeats)
            {
                PathLength(layout.Entrance.position, seat.StandPoint.position, out NavMeshPathStatus status);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, status, $"{seat.name} unreachable from the entrance");
                PathLength(seat.StandPoint.position, layout.Exit.position, out status);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, status, $"Exit unreachable from {seat.name}");
            }
        }

        [UnityTest]
        public IEnumerator CustomerPrefab_IsReadyForTask6()
        {
            yield return LoadCinema();
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            GameObject prefab = layout.CustomerPrefab;
            Assert.IsNotNull(prefab, "SceneLayout.CustomerPrefab is not set");
            Assert.AreEqual(GameLayers.CustomerIndex, prefab.layer);
            var capsule = prefab.GetComponent<CapsuleCollider>();
            Assert.AreEqual(1.7f, capsule.height, 0.001f);
            Assert.AreEqual(0.3f, capsule.radius, 0.001f);
            var agent = prefab.GetComponent<NavMeshAgent>();
            Assert.AreEqual(0.3f, agent.radius, 0.001f);
            Assert.AreEqual(1.7f, agent.height, 0.001f);
            Assert.IsNotNull(prefab.transform.Find("Visual"), "Customer needs a Visual child");
            Assert.IsNotNull(prefab.GetComponent<Customer>());
            Assert.IsNotNull(prefab.GetComponent<CustomerMover>());
        }

        [UnityTest]
        public IEnumerator Stands_CanServeCustomerAtQueueSlotZero()
        {
            yield return LoadCinema();
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            float reach = CinemaGame.Instance.Config.InteractDistance;
            float eyeHeight = CinemaGame.Instance.Config.EyeHeight;
            var pairs = new[] { (layout.BoxOfficeStand, layout.TicketQueue[0]), (layout.PopcornStand, layout.PopcornQueue[0]) };
            foreach (var (stand, slot) in pairs)
            {
                var customer = new GameObject("QueueCustomer") { layer = GameLayers.CustomerIndex };
                customer.transform.position = slot.position;
                var capsule = customer.AddComponent<CapsuleCollider>();
                capsule.radius = 0.3f; capsule.height = 1.7f; capsule.center = new Vector3(0, 0.85f, 0);

                Vector3 eye = stand.position + Vector3.up * eyeHeight;
                // The ticket monitor stands before the body; the face must stay free above it.
                Vector3 aim = slot.position + Vector3.up * (stand == layout.BoxOfficeStand ? 1.45f : 1.2f);
                bool hit = Physics.Raycast(eye, (aim - eye).normalized, out RaycastHit info, reach,
                    ~(1 << GameLayers.PlayerIndex), QueryTriggerInteraction.Ignore);
                Assert.IsTrue(hit, $"{stand.name}: nothing within {reach} m");
                Assert.AreEqual(capsule, info.collider, $"{stand.name}: {info.collider.name} is in the way");
                Object.Destroy(customer);
            }
        }
    }
}
