using System.Collections;
using System.Collections.Generic;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Cinema.Tests.PlayMode
{
    public class UseProbe : HeldTool
    {
        public readonly List<bool> Calls = new List<bool>();
        public override void Use(bool pressed) { Calls.Add(pressed); }
    }

    public class ControlTests : PlayTestBase
    {
        private static UseProbe MakeProbe()
        {
            var go = new GameObject("Probe") { layer = GameLayers.ToolIndex };
            go.AddComponent<BoxCollider>().size = new Vector3(0.2f, 0.2f, 0.2f);
            return go.AddComponent<UseProbe>();
        }

        [UnityTest]
        public IEnumerator InputLock_NeedsEveryOwnerToUnlock()
        {
            yield return LoadCinema();
            CinemaGame game = CinemaGame.Instance;
            var a = new object(); var b = new object();
            Assert.IsFalse(game.InputLocked);
            game.LockInput(a); game.LockInput(b);
            game.UnlockInput(a);
            Assert.IsTrue(game.InputLocked, "Second owner still holds the lock");
            game.UnlockInput(b);
            Assert.IsFalse(game.InputLocked);
        }

        [UnityTest]
        public IEnumerator PauseAndResume_WhileLocked_KeepsCursorFree()
        {
            yield return LoadCinema();
            CinemaGame game = CinemaGame.Instance;
            var owner = new object();
            Assert.IsFalse(game.CursorFree);
            game.LockInput(owner);
            Assert.IsTrue(game.CursorFree);
            game.SetPaused(true);
            game.SetPaused(false);
            Assert.IsTrue(game.CursorFree, "Resume must not grab the cursor while a panel holds the lock");
            game.UnlockInput(owner);
            Assert.IsFalse(game.CursorFree);
            game.SetPaused(true);
            Assert.IsTrue(game.CursorFree);
            game.SetPaused(false);
        }

        [UnityTest]
        public IEnumerator Escape_WhileLocked_RaisesEventInsteadOfPausing()
        {
            yield return LoadCinema();
            CinemaGame game = CinemaGame.Instance;
            int raised = 0;
            game.EscapePressed += () => raised++;
            var owner = new object();
            game.LockInput(owner);
            Press(keyboard.escapeKey);
            yield return null; yield return null;
            Release(keyboard.escapeKey);
            Assert.AreEqual(1, raised);
            Assert.IsFalse(game.Paused);
            game.UnlockInput(owner);
        }

        [UnityTest]
        public IEnumerator Escape_PausesAndResumes()
        {
            yield return LoadCinema();
            CinemaGame game = CinemaGame.Instance;
            Press(keyboard.escapeKey);
            yield return null; yield return null;
            Release(keyboard.escapeKey);
            yield return null;
            Assert.IsTrue(game.Paused);
            Assert.AreEqual(0f, Time.timeScale);
            Press(keyboard.escapeKey);
            yield return null; yield return null;
            Release(keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(game.Paused);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Use_ReleaseIsSent_WhenInputLocks()
        {
            yield return LoadCinema();
            var hand = Object.FindFirstObjectByType<Hand>();
            Object.FindFirstObjectByType<PlayerController>().TeleportTo(new Vector3(8f, 0f, 12.5f), 90f);
            UseProbe probe = MakeProbe();
            Assert.IsTrue(hand.TryTake(probe));
            Press(mouse.leftButton);
            yield return null; yield return null;
            CollectionAssert.AreEqual(new[] { true }, probe.Calls);

            var owner = new object();
            CinemaGame.Instance.LockInput(owner);
            yield return null; yield return null;
            CollectionAssert.AreEqual(new[] { true, false }, probe.Calls, "Locking input must release the held use button");
            Release(mouse.leftButton);
            CinemaGame.Instance.UnlockInput(owner);
        }

        [UnityTest]
        public IEnumerator Use_ReleaseIsSent_BeforeToolLeavesTheHand()
        {
            yield return LoadCinema();
            var hand = Object.FindFirstObjectByType<Hand>();
            Object.FindFirstObjectByType<PlayerController>().TeleportTo(new Vector3(8f, 0f, 12.5f), 90f);
            UseProbe probe = MakeProbe();
            Assert.IsTrue(hand.TryTake(probe));
            Press(mouse.leftButton);
            yield return null; yield return null;
            hand.Drop();
            CollectionAssert.AreEqual(new[] { true, false }, probe.Calls);
            Release(mouse.leftButton);
        }

        [UnityTest]
        public IEnumerator LookingAtShelfTool_E_TakesIt_G_DropsIt()
        {
            yield return LoadCinema();
            var player = Object.FindFirstObjectByType<PlayerController>();
            var hand = Object.FindFirstObjectByType<Hand>();
            HeldTool flashlight = Tool(ToolType.Flashlight);
            player.TeleportTo(new Vector3(1.8f, 0f, 22.3f), 0f);
            yield return null;
            player.LookAt(flashlight.transform.TransformPoint(flashlight.Box.center));
            yield return null;

            Press(keyboard.eKey);
            yield return null; yield return null;
            Release(keyboard.eKey);
            Assert.AreEqual(ToolType.Flashlight, hand.Held, "E on a looked-at tool should pick it up");
            yield return null; // let the released E arrive: the G event would otherwise carry E as pressed again

            Press(keyboard.gKey);
            yield return null; yield return null;
            Release(keyboard.gKey);
            Assert.AreEqual(ToolType.None, hand.Held);
            Assert.IsFalse(flashlight.IsHeld);
            Assert.Less(Vector3.Distance(flashlight.transform.position, player.transform.position), 2f);
        }

        [UnityTest]
        public IEnumerator Sprint_MovesAtRunSpeed()
        {
            yield return LoadCinema();
            var player = Object.FindFirstObjectByType<PlayerController>();
            player.TeleportTo(new Vector3(8f, 0f, 12.5f), 90f);
            yield return null;
            Vector3 start = player.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift)); // one event: two single Press calls can overwrite each other
            float t0 = Time.time;
            yield return WaitUntil(() => Time.time - t0 >= 1f, 15f, "one second of game time");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            float distance = Vector3.Distance(start, player.transform.position);
            Assert.That(distance, Is.InRange(4.6f, 6.4f), "Running should cover about 5.5 m per second");
        }
    }
}
