using System.Collections;
using System.Linq;
using Cinema.Core;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;
namespace Cinema.Tests.PlayMode
{
    public class TicketSalesTests : PlayTestBase
    {
        private CinemaGame game;
        private TicketDesk Desk => game.Spawner.Desk;
        private TicketPanel Panel => Object.FindFirstObjectByType<TicketPanel>();
        private IEnumerator Open(float patience = 600)
        {
            yield return LoadCinema(); game = CinemaGame.Instance;
            game.Config.BoxOfficeSeconds = 1000; game.Config.PatienceSeconds = patience; game.Config.SpawnWindowSeconds = 2;
            game.Config.PopcornShare = 0;
            foreach (var c in game.Spawner.Customers.ToArray()) c.Leave(false);
            game.Spawner.BeginSession(2); Time.timeScale = 5;
            yield return Ready(); Desk.Interact(null); yield return null;
        }
        private IEnumerator Ready() => WaitUntil(() => game.Spawner.TicketQueue.FrontReady && game.Spawner.TicketQueue.Front.Seat != null, 30, "held front seat");
        [TearDown] public override void TearDown() { Time.timeScale = 1; base.TearDown(); }
        [UnityTest] public IEnumerator BubbleMatchesSeatTaken_TwoSalesWithoutLeaving_NoFastClickDuplicate()
        {
            yield return Open(); FilmSession.Instance.Door.Interact(null);
            for (int i = 0; i < 2; i++)
            {
                yield return Ready(); var c = game.Spawner.TicketQueue.Front; var seat = c.Seat;
                Assert.AreEqual(seat.Name, c.RequestedSeatName); Assert.IsTrue(c.SeatBubbleVisible);
                StringAssert.Contains(seat.Name, c.SeatRequestText);
                Panel.Select(seat); Panel.Sell(); Panel.Sell(); Panel.Select(seat, true);
                yield return WaitUntil(() => c.HasTicket, 5, "automatic sale");
                Assert.IsTrue(Panel.IsOpen); Assert.IsFalse(c.SeatBubbleVisible); Assert.AreSame(seat, c.Seat);
                yield return WaitUntil(() => c.State == CustomerState.Seated, 40, "named seat taken");
                Assert.AreEqual((i + 1) * game.Config.TicketPrice, game.Ledger.TicketIncome);
            }
        }
        [UnityTest] public IEnumerator WrongAndSoldSeats_LeaveClearsSelectionAndBubble()
        {
            yield return Open(); var c = game.Spawner.TicketQueue.Front;
            var wrong = game.Spawner.Layout.ActiveSeats.First(s => s != c.Seat); float mood = c.Mood.Value;
            Panel.Select(wrong); Panel.Sell();
            Assert.AreEqual(mood - 5, c.Mood.Value); Assert.IsNull(Panel.Selected);
            Panel.Sell(); Assert.AreEqual(mood - 5, c.Mood.Value, "cleared selection cannot repeat the penalty");
            Assert.IsFalse(Desk.IsPrinting); Assert.AreEqual(0, game.Ledger.TicketIncome);
            Panel.Select(c.Seat); c.Leave(true); yield return null;
            Assert.IsNull(Panel.Selected); Assert.IsFalse(c.SeatBubbleVisible);
            yield return Ready(); c = game.Spawner.TicketQueue.Front; var sold = c.Seat;
            Panel.Select(sold, true); yield return WaitUntil(() => c.HasTicket, 5, "sold seat");
            Panel.Select(sold, true); Assert.IsNull(Panel.Selected);
            Assert.AreEqual(game.Config.TicketPrice, game.Ledger.TicketIncome);
        }
        [UnityTest] public IEnumerator EscapeRestoresCameraCursorWithoutPause_AndFilmCloses()
        {
            yield return Open(); Panel.Close();
            var camera = Camera.main; var p = camera.transform.localPosition; var r = camera.transform.localRotation;
            float fov = camera.fieldOfView;
            var player = Object.FindFirstObjectByType<PlayerController>(); Vector3 playerPosition = player.transform.position;
            var cursor = Cursor.lockState; bool visible = Cursor.visible;
            Desk.Interact(null); yield return new WaitForSecondsRealtime(.35f);
            Press(keyboard.wKey); yield return null; Release(keyboard.wKey);
            Assert.Less(Vector3.Distance(playerPosition, player.transform.position), .001f);
            Assert.AreEqual(0, player.GetComponent<PlayerArmsCamera>().ArmsCamera.cullingMask);
            Assert.AreEqual(camera.fieldOfView, player.GetComponent<PlayerArmsCamera>().ArmsCamera.fieldOfView);
            Press(keyboard.escapeKey); yield return null; Release(keyboard.escapeKey); yield return null;
            Assert.IsFalse(Panel.IsOpen); Assert.IsFalse(game.Paused);
            Assert.AreEqual(fov, camera.fieldOfView); Assert.IsFalse(player.GetComponent<PlayerArms>().HiddenForTicket);
            Assert.AreEqual(cursor, Cursor.lockState); Assert.AreEqual(visible, Cursor.visible);
            Assert.Less(Vector3.Distance(p, camera.transform.localPosition), .001f);
            Assert.Less(Quaternion.Angle(r, camera.transform.localRotation), .01f);
            Desk.Interact(null); Assert.IsTrue(Panel.IsOpen);
            game.Flow.TryStartFilm(); yield return null; Assert.IsFalse(Panel.IsOpen);
        }
        [UnityTest] public IEnumerator RealMouse_SelectsSeatThenSells()
        {
#if UNITY_EDITOR
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) // run with -Graphics for 1080p
                UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Ticket screen 1080p");
            yield return null;
#endif
            yield return Open(); yield return new WaitForSecondsRealtime(.4f);
            var c = game.Spawner.TicketQueue.Front;
            var root = Panel.GetComponent<UIDocument>().rootVisualElement;
            var button = root.Q<Button>("seat-" + c.Seat.Name);
            Assert.IsNotNull(button);
            Debug.Log($"[Cinema] Ticket pointer check at {Screen.width}x{Screen.height}");
            yield return Click(button, root);
            Assert.AreSame(c.Seat, Panel.Selected, "real UI pointer chooses the seat");
            yield return Click(root.Q<Button>("sell"), root);
            yield return WaitUntil(() => c.HasTicket, 5, "two mouse clicks sell");
        }
        private IEnumerator Click(VisualElement button, VisualElement root)
        {
            yield return WaitUntil(() => button.worldBound.width > 30, 3, button.name + " layout");
            Vector2 centre = button.worldBound.center, size = root.panel.visualTree.layout.size;
            Set(mouse.position, new Vector2(centre.x / size.x * Screen.width, Screen.height - centre.y / size.y * Screen.height));
            yield return null; yield return null;
            Press(mouse.leftButton); yield return null; yield return null; Release(mouse.leftButton); yield return null;
        }
        [UnityTest] public IEnumerator PatienceRunsWhileSelected()
        {
            yield return Open(40);
            var c = game.Spawner.TicketQueue.Front;
            Panel.Select(c.Seat);
            yield return WaitUntil(() => c.State == CustomerState.Leaving, 15, "patience still runs with panel open");
            Assert.IsNull(Panel.Selected); Assert.IsFalse(c.SeatBubbleVisible); Assert.IsTrue(Panel.IsOpen);
            Assert.AreEqual(0, game.Ledger.TicketIncome);
        }
        [UnityTest] public IEnumerator DepartureDuringPrint_DoesNotBookMoneyOrKeepHold()
        {
            yield return Open(); var c = game.Spawner.TicketQueue.Front;
            game.Config.TicketPrintSeconds = 5;
            Panel.Select(c.Seat); Panel.Sell(); Assert.IsTrue(Desk.IsPrinting);
            c.Leave(false); yield return null;
            Assert.IsFalse(Desk.IsPrinting); Assert.IsNull(Panel.Selected);
            Assert.AreEqual(-1, game.Spawner.Seats.Sales.SeatFor(c.Id));
            Assert.AreEqual(0, game.Ledger.TicketIncome);
        }
        [UnityTest] public IEnumerator RealEAtMonitorOpens_AndExtraSceneRowBuildsButtons()
        {
            yield return Open(); Panel.Close();
            var player = Object.FindFirstObjectByType<PlayerController>();
            player.TeleportTo(game.Spawner.Layout.BoxOfficeStand.position, 180);
            player.LookAt(Desk.transform.TransformPoint(new Vector3(-.1f, 1.27f, .02f)));
            yield return null;
            Assert.AreEqual("prompt.ticket_screen", Object.FindFirstObjectByType<Interactor>().PromptKey);
            Press(keyboard.eKey); yield return null; Release(keyboard.eKey); yield return null;
            Assert.IsTrue(Panel.IsOpen);
            var extra = new GameObject("ExtraSceneSeat").AddComponent<Seat>();
            try
            {
                extra.Row = game.Spawner.Layout.ActiveSeats.Max(s => s.Row) + 1; extra.Column = 0;
                var root = Panel.GetComponent<UIDocument>().rootVisualElement;
                new TicketPanelView(root, game.Spawner.Layout.ActiveSeats.Concat(new[] { extra }).ToArray(), (_, __) => { }, () => { });
                Assert.IsNotNull(root.Q<Button>("seat-" + extra.Name));
            }
            finally { Object.Destroy(extra.gameObject); }
        }
        [UnityTest] public IEnumerator ExternalLockCloses_EmptyQueueCanLeave_ECloses()
        {
            yield return Open(); object other = new object(); game.LockInput(other); yield return null;
            Assert.IsFalse(Panel.IsOpen); Assert.IsTrue(game.InputLocked); game.UnlockInput(other);
            foreach (var c in game.Spawner.Customers.ToArray()) c.Leave(false);
            Desk.Interact(null); yield return null; Assert.IsTrue(Panel.IsOpen);
            Press(keyboard.eKey); yield return null; Release(keyboard.eKey); yield return null;
            Assert.IsFalse(Panel.IsOpen); Assert.IsFalse(game.InputLocked);
        }
    }
}
