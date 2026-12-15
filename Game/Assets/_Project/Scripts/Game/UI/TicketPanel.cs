using System;
using System.Collections.Generic;
using System.Linq;
using Cinema.Core;
using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;
namespace Cinema.Game
{
    /// <summary>Real scene chairs in screen order; also used by delivery captures.</summary>
    public sealed class TicketPanelView
    {
        private readonly VisualElement root;
        private readonly Dictionary<Seat, Button> buttons = new Dictionary<Seat, Button>();
        public TicketPanelView(VisualElement root, Seat[] seats, Action<Seat, bool> select, Action sell)
        {
            this.root = root;
            root.Q<Button>("sell").clicked += sell;
            SetSeats(seats, select);
        }
        public void SetSeats(Seat[] seats, Action<Seat, bool> select)
        {
            buttons.Clear();
            var grid = root.Q("seats"); grid.Clear();
            foreach (var row in seats.GroupBy(s => s.Row).OrderBy(g => g.Key))
            {
                var line = new VisualElement(); line.AddToClassList("ticket-seat-row");
                var letter = new Label(((char)('A' + row.Key)).ToString()); letter.AddToClassList("ticket-row-letter"); line.Add(letter);
                foreach (Seat seat in row.OrderBy(s => s.Column))
                {
                    Seat chair = seat;
                    var button = new Button { name = "seat-" + seat.Name, focusable = false };
                    button.AddToClassList("ticket-seat");
                    // Pointer clickCount is supplied by UI Toolkit. A double click's first click only selects.
                    button.RegisterCallback<ClickEvent>(e => { if (e.button == 0) select(chair, e.clickCount == 2); });
                    line.Add(button); buttons.Add(seat, button);
                }
                grid.Add(line);
            }
        }
        public void Apply(Func<Seat, bool> sold, Seat selected, int occupied, int waiting, int price, string message, bool busy)
        {
            root.Q<Label>("hall").text = Loc.T("ticket.hall");
            root.Q<Label>("sold").text = Loc.T("ticket.sold", occupied, buttons.Count);
            root.Q<Label>("screen-line").text = Loc.T("ticket.screen");
            foreach (var pair in buttons)
            {
                bool taken = sold(pair.Key), chosen = selected == pair.Key;
                pair.Value.text = (taken ? "× " : chosen ? "✓ " : "") + (pair.Key.Column + 1);
                pair.Value.EnableInClassList("sold", taken); pair.Value.EnableInClassList("selected", chosen);
                pair.Value.tooltip = pair.Key.Name + (taken ? " · " + Loc.T("ticket.already_sold") : "");
            }
            root.Q<Label>("selected").text = Loc.T("ticket.selected", selected != null ? selected.Name : Loc.T("ticket.none"));
            root.Q<Button>("sell").text = Loc.T("ticket.sell", price);
            root.Q<Button>("sell").SetEnabled(selected != null && !busy);
            root.Q<Label>("waiting").text = Loc.T("ticket.waiting", waiting);
            root.Q<Label>("message").text = message;
            root.Q<Label>("exit").text = Loc.T("ticket.exit");
        }
    }

    [RequireComponent(typeof(UIDocument)), DefaultExecutionOrder(25)]
    public sealed class TicketPanel : MonoBehaviour
    {
        private CinemaGame game;
        private TicketDesk desk;
        private VisualElement root, panel;
        private Label bubble;
        private TicketPanelView view;
        private Camera cameraView;
        private PlayerArms arms;
        private Vector3 savedPosition, fromPosition;
        private Quaternion savedRotation, fromRotation;
        private CursorLockMode savedCursor;
        private bool savedCursorVisible, savedArmsHidden;
        private float openedAt;
        private int openedFrame;
        private Customer serving;
        private string messageKey = "ticket.choose";
        private SceneLayout layout;
        /// <summary>View over the monitor, relative to the desk: the customer's face left, the hall plan right.</summary>
        public static readonly Vector3 EyeOffset = new Vector3(-.45f, 1.85f, 1.0f);
        public static readonly Vector3 LookOffset = new Vector3(-1.0f, 1.45f, -1.1f);
        public bool IsOpen { get; private set; }
        public Seat Selected { get; private set; }
        private void Start()
        {
            game = CinemaGame.Instance;
            root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q("ticket-panel"); bubble = root.Q<Label>("seat-bubble");
            root.pickingMode = PickingMode.Ignore;
            cameraView = game.Spawner.View.GetComponent<Camera>();
            arms = cameraView.GetComponentInParent<PlayerArms>();
            layout = game.Spawner.Layout;
            view = new TicketPanelView(root, layout.ActiveSeats, Select, Sell);
            layout.SeatsChanged += Rebuild;
            game.EscapePressed += Close; game.InputLockAdded += OnLock; game.Flow.PhaseChanged += OnPhase;
        }
        private void Rebuild() => view.SetSeats(layout.ActiveSeats, Select);
        private void OnLock(object owner) { if (!ReferenceEquals(owner, this)) Close(); }
        private void OnPhase(DayPhase phase) { if (phase != DayPhase.BoxOffice) Close(); }
        public void Open(TicketDesk source)
        {
            if (IsOpen || game == null || game.CursorFree || game.Flow.Phase != DayPhase.BoxOffice) return;
            desk = source; cameraView = game.Spawner.View.GetComponent<Camera>();
            savedPosition = cameraView.transform.localPosition; savedRotation = cameraView.transform.localRotation;
            fromPosition = cameraView.transform.position; fromRotation = cameraView.transform.rotation;
            savedCursor = Cursor.lockState; savedCursorVisible = Cursor.visible;
            if (arms != null) { savedArmsHidden = arms.HiddenForTicket; arms.HiddenForTicket = true; }
            openedAt = Time.unscaledTime; openedFrame = Time.frameCount;
            serving = game.Spawner.TicketQueue.Front;
            Selected = null; messageKey = "ticket.choose";
            IsOpen = true; desk.OpenScreen(); game.LockInput(this); panel.RemoveFromClassList("hidden"); Refresh();
        }
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (desk != null) desk.PlayerServing = false;
            Selected = null;
            if (cameraView != null) { cameraView.transform.localPosition = savedPosition; cameraView.transform.localRotation = savedRotation; }
            if (arms != null) arms.HiddenForTicket = savedArmsHidden;
            panel?.AddToClassList("hidden");
            if (game != null) { game.UnlockInput(this); game.RestoreCursor(savedCursor, savedCursorVisible); }
        }
        public void Select(Seat seat, bool doubleClick = false)
        {
            if (!IsOpen || desk.IsPrinting) return;
            SyncCustomer();
            if (game.Spawner.Seats.IsSold(seat)) { messageKey = "ticket.already_sold"; Refresh(); return; }
            var front = game.Spawner.TicketQueue;
            if (!front.FrontReady || front.Front.Seat == null) { messageKey = "ticket.no_customer"; Refresh(); return; }
            Selected = seat; messageKey = "ticket.choose";
            if (doubleClick) Sell(); else Refresh();
        }
        public void Sell()
        {
            if (!IsOpen || desk.IsPrinting) return;
            SyncCustomer();
            if (Selected == null) return;
            var result = desk.TrySell(Selected);
            messageKey = result == TicketSaleResult.Sold ? "ticket.printing" : result == TicketSaleResult.WrongSeat ?
                "ticket.objection" : result == TicketSaleResult.AlreadySold ? "ticket.already_sold" : "ticket.no_customer";
            if (result != TicketSaleResult.Sold) Selected = null;
            Refresh();
        }
        private void SyncCustomer()
        {
            var front = game.Spawner.TicketQueue.Front;
            if (serving == front) return;
            serving = front; Selected = null; messageKey = "ticket.choose";
        }
        private void Update()
        {
            if (!IsOpen) return;
            if (game.Flow.Phase != DayPhase.BoxOffice) { Close(); return; }
            if (openedFrame != Time.frameCount && game.Controls.FindActionMap("Gameplay")["Interact"].WasPressedThisFrame()) { Close(); return; }
            float t = Mathf.Clamp01((Time.unscaledTime - openedAt) / game.Config.TicketViewEaseSeconds);
            Vector3 target = desk.transform.TransformPoint(EyeOffset);
            Quaternion rotation = Quaternion.LookRotation(desk.transform.TransformPoint(LookOffset) - target);
            cameraView.transform.SetPositionAndRotation(Vector3.Lerp(fromPosition, target, Mathf.SmoothStep(0, 1, t)),
                Quaternion.Slerp(fromRotation, rotation, Mathf.SmoothStep(0, 1, t)));
            SyncCustomer(); Refresh();
        }
        private void Refresh()
        {
            if (!IsOpen) return;
            var queue = game.Spawner.TicketQueue;
            view.Apply(game.Spawner.Seats.IsSold, Selected, game.Spawner.Seats.Sales.SoldCount,
                queue.Count + queue.WaitingCount, game.Config.TicketPrice, Loc.T(messageKey, serving != null ? serving.RequestedSeatName : ""), desk.IsPrinting);
        }
        private void LateUpdate()
        {
            if (game == null || bubble == null) return;
            var front = game.Spawner.TicketQueue.Front;
            bool visible = front != null && front.SeatBubbleVisible && !game.Paused;
            Vector3 point = visible ? cameraView.WorldToScreenPoint(front.transform.position + Vector3.up * game.Config.TicketBubbleHeight) : Vector3.zero;
            visible &= point.z > 0;
            bubble.EnableInClassList("hidden", !visible);
            if (!visible) return;
            bubble.text = front.SeatRequestText;
            float x = point.x / Screen.width * root.resolvedStyle.width;
            float y = (1 - point.y / Screen.height) * root.resolvedStyle.height;
            bubble.style.left = Mathf.Clamp(x - bubble.resolvedStyle.width * .5f, 16, root.resolvedStyle.width - bubble.resolvedStyle.width - 16);
            bubble.style.top = Mathf.Max(16, y - bubble.resolvedStyle.height);
        }
        private void OnDisable() => Close();
        private void OnDestroy()
        {
            if (layout != null) layout.SeatsChanged -= Rebuild;
            if (game == null) return;
            game.EscapePressed -= Close; game.InputLockAdded -= OnLock; game.Flow.PhaseChanged -= OnPhase;
        }
    }
}
