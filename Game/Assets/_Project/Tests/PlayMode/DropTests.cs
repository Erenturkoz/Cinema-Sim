using System.Collections;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Cinema.Tests.PlayMode
{
    public class DropTests : PlayTestBase
    {
        private static bool Overlaps(HeldTool tool)
        {
            BoxCollider box = tool.Box;
            int solid = ~((1 << GameLayers.ToolIndex) | (1 << GameLayers.PlayerIndex) | (1 << GameLayers.CustomerIndex));
            return Physics.CheckBox(tool.transform.TransformPoint(box.center), box.size * 0.475f, tool.transform.rotation, solid, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Drops each long and short tool while facing an obstacle and returns the dropped tools' z.</summary>
        private IEnumerator DropFacing(Vector3 position, System.Action<HeldTool> check)
        {
            yield return LoadCinema();
            var player = Object.FindFirstObjectByType<PlayerController>();
            var hand = Object.FindFirstObjectByType<Hand>();
            foreach (ToolType type in new[] { ToolType.Mop, ToolType.Flashlight })
            {
                player.TeleportTo(position, 0f);
                yield return null;
                HeldTool tool = Tool(type);
                Assert.IsTrue(hand.TryTake(tool));
                hand.Drop();
                yield return null;
                Assert.IsFalse(tool.IsHeld);
                Assert.IsFalse(Overlaps(tool), $"{type} was dropped inside a solid collider at {tool.transform.position}");
                check(tool);
                tool.ReturnHome();
            }
        }

        [UnityTest]
        public IEnumerator Drop_FacingWall_StaysOnPlayersSide()
        {
            yield return DropFacing(new Vector3(20f, 0f, 15.2f), t =>
                Assert.Less(t.transform.position.z, 15.85f, "Tool went through the foyer north wall"));
        }

        [UnityTest]
        public IEnumerator Drop_FacingClosedHallDoor_StaysInFoyer()
        {
            yield return DropFacing(new Vector3(30f, 0f, 15.0f), t =>
                Assert.Less(t.transform.position.z, 16f, "Tool went through the closed hall door"));
        }

        [UnityTest]
        public IEnumerator Drop_FacingPopcornMachine_StaysInFront()
        {
            yield return DropFacing(new Vector3(18f, 0f, 7.6f), t =>
                Assert.Less(t.transform.position.z, 8.6f, "Tool landed on or behind the popcorn counter"));
        }

        [UnityTest]
        public IEnumerator Player_CannotWalkOffTheSidewalk()
        {
            yield return LoadCinema();
            var player = Object.FindFirstObjectByType<PlayerController>();
            player.TeleportTo(new Vector3(33f, 0f, -8f), 90f);
            yield return null;
            Press(keyboard.wKey);
            float t0 = Time.time;
            yield return WaitUntil(() => Time.time - t0 >= 2.5f, 15f, "2.5 s of walking");
            Release(keyboard.wKey);
            Assert.LessOrEqual(player.transform.position.x, 36.01f, "Player walked past the sidewalk edge");
            Assert.Greater(player.transform.position.y, -1f);
        }

        [UnityTest]
        public IEnumerator Player_FallingBelowFloor_RespawnsAtBoxOffice()
        {
            yield return LoadCinema();
            var player = Object.FindFirstObjectByType<PlayerController>();
            var layout = Object.FindFirstObjectByType<SceneLayout>();
            player.TeleportTo(new Vector3(8f, -10f, 12f), 0f);
            yield return WaitUntil(() => player.transform.position.y > -1f, 5f, "respawn above the floor");
            Assert.Less(Vector3.Distance(player.transform.position, layout.BoxOfficeStand.position), 1f);
        }
    }
}
