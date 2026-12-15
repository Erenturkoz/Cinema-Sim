using System.Collections;
using System.Linq;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Cinema.Tests.PlayMode
{
    public class PlacementTests : PlayTestBase
    {
        [UnityTest]
        public IEnumerator ToolShelf_AllThreeToolsReturn_WithOtherTwoStillThere()
        {
            yield return LoadCinema();
            var player = Object.FindFirstObjectByType<PlayerController>();
            var hand = Object.FindFirstObjectByType<Hand>();
            var shelf = Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Single(c => c.name == "ToolShelf");
            foreach (ToolType type in new[] { ToolType.Mop, ToolType.Flashlight, ToolType.RepairKit })
            {
                var tool = Tool(type);
                player.TeleportTo(new Vector3(tool.HomePosition.x, 0, 22.3f), 0);
                player.LookAt(tool.transform.TransformPoint(tool.Box.center));
                Assert.IsTrue(hand.TryTake(tool));
                yield return null;
                Assert.IsTrue(hand.HasPlacementPreview, $"{type}: shelf preview missing");
                Vector3 predicted = hand.PlacementPosition;
                float yaw = hand.PlacementYaw;
                Assert.That(predicted.y, Is.InRange(1f, 1.03f), $"{type}: must return to shelf, not floor");
                hand.Drop();
                Assert.IsFalse(tool.IsHeld, $"{type}: remained in hand");
                Assert.AreEqual(predicted, tool.transform.position);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(yaw, tool.transform.eulerAngles.y)), .001f);
                Assert.GreaterOrEqual(tool.Box.bounds.min.z, shelf.bounds.min.z);
                Assert.LessOrEqual(tool.Box.bounds.max.z, shelf.bounds.max.z);
                foreach (var other in HeldTool.All)
                    if (other != tool)
                        Assert.IsFalse(Physics.ComputePenetration(tool.Box, tool.transform.position, tool.transform.rotation,
                            other.Box, other.transform.position, other.transform.rotation, out _, out _), $"{type} overlaps {other.Type}");
            }
        }

        [UnityTest]
        public IEnumerator SmallSurface_WithoutRoom_FallsBackToFloor()
        {
            yield return LoadCinema();
            var player = Object.FindFirstObjectByType<PlayerController>();
            var hand = Object.FindFirstObjectByType<Hand>();
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                pedestal.transform.position = new Vector3(23, .5f, 12);
                pedestal.transform.localScale = new Vector3(.3f, 1, .3f);
                player.TeleportTo(new Vector3(23, 0, 10.9f), 0);
                player.LookAt(new Vector3(23, 1, 12));
                Assert.IsTrue(hand.TryTake(Tool(ToolType.RepairKit)));
                Physics.SyncTransforms();
                yield return null;
                Assert.IsTrue(hand.HasPlacementPreview);
                Assert.That(hand.PlacementPosition.y, Is.InRange(0f, .03f));
                hand.Drop();
                Assert.AreEqual(ToolType.None, hand.Held);
            }
            finally { Object.Destroy(pedestal); }
        }

        [UnityTest]
        public IEnumerator FloorSearch_FindsSpaceBesidePreviouslyDroppedMop()
        {
            yield return LoadCinema();
            var player = Object.FindFirstObjectByType<PlayerController>();
            var hand = Object.FindFirstObjectByType<Hand>();
            // The desk covers the forward floor probes; the first drop covers the probe at our feet.
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            player.TeleportTo(layout.BoxOfficeStand.position, layout.BoxOfficeStand.eulerAngles.y);
            var mop = Tool(ToolType.Mop);
            var flashlight = Tool(ToolType.Flashlight);
            Assert.IsTrue(hand.TryTake(mop));
            hand.Drop();
            Assert.AreEqual(ToolType.None, hand.Held);
            Assert.IsTrue(hand.TryTake(flashlight));
            hand.Drop();
            Assert.AreEqual(ToolType.None, hand.Held);
            Assert.IsFalse(flashlight.GetComponentInChildren<Light>().enabled);
            Assert.IsFalse(Physics.ComputePenetration(mop.Box, mop.transform.position, mop.transform.rotation,
                flashlight.Box, flashlight.transform.position, flashlight.transform.rotation, out _, out _));
        }

        [UnityTest]
        public IEnumerator StorageShelf_FitsEightBucketsAsAnOrdinarySurface()
        {
            yield return LoadCinema();
            var shelf = GameObject.Find("PopcornStorageShelf");
            Assert.IsNotNull(shelf, "regenerate the greybox before PlayMode");
            var player = Object.FindFirstObjectByType<PlayerController>();
            var who = Object.FindFirstObjectByType<Interactor>();
            var stack = Object.FindFirstObjectByType<BucketStack>();
            player.TeleportTo(shelf.transform.position + Vector3.forward * 1.1f, 180);
            for (int i = 0; i < 8; i++)
            {
                Vector3 target = shelf.transform.position + new Vector3((i - 3.5f) * .45f, 1, 0);
                player.LookAt(target);
                stack.Interact(who);
                var tool = who.Hand.Current;
                who.Hand.Drop();
                Assert.IsFalse(tool.IsHeld, $"shelf bucket {i}");
                Assert.AreEqual(1.01f, tool.transform.position.y, .015f);
                Assert.IsNull(tool.GetComponent<NavMeshObstacle>());
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Counter_PlacementPreviewPickupAndReachability()
        {
            yield return LoadCinema();
            var player = Object.FindFirstObjectByType<PlayerController>();
            var who = Object.FindFirstObjectByType<Interactor>();
            player.TeleportTo(new Vector3(4, 0, 9.85f), 180);
            player.LookAt(new Vector3(4, 1, 9));
            Object.FindFirstObjectByType<BucketStack>().Interact(who);
            yield return null;
            Assert.IsTrue(who.Hand.HasPlacementPreview);
            Vector3 predicted = who.Hand.PlacementPosition;
            var tool = who.Hand.Current;
            who.Hand.Drop();
            Assert.IsFalse(tool.IsHeld);
            Assert.AreEqual(predicted, tool.transform.position);
            Assert.That(tool.transform.position.y, Is.InRange(1f, 1.05f));
            var desk = Object.FindFirstObjectByType<TicketDesk>().GetComponent<BoxCollider>();
            Assert.IsFalse(Physics.ComputePenetration(tool.Box, tool.transform.position, tool.transform.rotation,
                desk, desk.transform.position, desk.transform.rotation, out _, out _), "Bucket must be above the counter collider");
            // No FixedUpdate or test-side SyncTransforms: Drop must publish its final collider pose.
            Vector3 center = tool.transform.TransformPoint(tool.Box.center);
            Assert.IsTrue(Physics.Raycast(who.transform.position, (center - who.transform.position).normalized,
                out var hit, CinemaGame.Instance.Config.InteractDistance, ~(1 << GameLayers.PlayerIndex), QueryTriggerInteraction.Ignore));
            Assert.AreSame(tool, hit.collider.GetComponentInParent<HeldTool>(),
                $"First hit {hit.collider.name}; bucket {tool.transform.position}, center {center}; desk {desk.bounds}");
            tool.ReturnHomeIfUnreachable(CinemaGame.Instance.Config.ToolReachMeters);
            Assert.IsTrue(tool != null && tool.gameObject.activeSelf);
            Assert.IsNull(tool.GetComponent<NavMeshObstacle>());
            player.LookAt(tool.transform.position + Vector3.up * .14f);
            yield return null;
            Assert.AreSame(tool, who.Target);
            Assert.IsTrue(who.Hand.TryTake(tool));
            tool.GetComponent<Bucket>().Consume();
            yield return null;
            Assert.IsFalse(who.Hand.HasPlacementPreview);
        }

        [UnityTest]
        public IEnumerator OccupiedCounter_SearchesNearbyWithoutOverlap()
        {
            yield return LoadCinema();
            var player = Object.FindFirstObjectByType<PlayerController>();
            var who = Object.FindFirstObjectByType<Interactor>();
            var stack = Object.FindFirstObjectByType<BucketStack>();
            player.TeleportTo(new Vector3(4, 0, 9.85f), 180);
            player.LookAt(new Vector3(4, 1, 9));
            stack.Interact(who);
            var first = who.Hand.Current;
            who.Hand.Drop();
            stack.Interact(who);
            var second = who.Hand.Current;
            who.Hand.Drop();
            Assert.IsFalse(second.IsHeld);
            Assert.That(second.transform.position.y, Is.InRange(1f, 1.05f));
            Assert.IsFalse(Physics.ComputePenetration(first.Box, first.transform.position, first.transform.rotation,
                second.Box, second.transform.position, second.transform.rotation, out _, out _));
            yield return null;
        }

        [UnityTest]
        public IEnumerator EnclosedPlayer_NoValidPlacement_KeepsItemAndHidesPreview()
        {
            yield return LoadCinema();
            var player = Object.FindFirstObjectByType<PlayerController>();
            var hand = Object.FindFirstObjectByType<Hand>();
            Assert.IsTrue(hand.TryTake(Tool(ToolType.Flashlight)));
            player.TeleportTo(new Vector3(23, 0, 12), 0);
            var solid = GameObject.CreatePrimitive(PrimitiveType.Cube);
            solid.transform.position = player.transform.position + Vector3.up;
            solid.transform.localScale = new Vector3(6, 4, 6);
            Physics.SyncTransforms();
            yield return null;
            Assert.IsFalse(hand.HasPlacementPreview);
            int messages = 0;
            CinemaGame.Instance.MessageShown += key => { if (key == "msg.cannot_place") messages++; };
            hand.Drop();
            hand.Drop();
            Assert.AreEqual(ToolType.Flashlight, hand.Held);
            Assert.AreEqual(1, messages, "one refusal message while the placement stays invalid");
            Object.Destroy(solid);
        }
    }
}
