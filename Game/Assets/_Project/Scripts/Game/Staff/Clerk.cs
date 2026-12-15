using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    public sealed class Clerk : StaffMember
    {
        private TicketDesk desk;
        private Customer serving;
        private float started, lastTicket = float.NegativeInfinity;

        protected override void Awake()
        {
            base.Awake();
            desk = Game.Spawner.Desk;
        }

        private void OnEnable()
        {
            desk.PlayerTookOver += HandOver;
        }

        private void OnDisable()
        {
            if (desk != null) desk.PlayerTookOver -= HandOver;
        }

        private void HandOver()
        {
            lastTicket = float.NegativeInfinity;
            ResetService();
        }

        private void ResetService()
        {
            serving = null;
            Working = false;
            Pose("Idle");
        }

        private void LateUpdate()
        {
            if (Game.Paused) return;
            var queue = Game.Spawner.TicketQueue;
            if (Game.Flow.Phase != DayPhase.BoxOffice || desk.PlayerServing ||
                desk.IsPrinting || !queue.FrontReady)
            {
                ResetService();
                return;
            }

            var front = queue.Front;
            front.EnsureRequestedSeat();
            if (front.Seat == null) { ResetService(); return; }
            if (serving != front)
            {
                serving = front;
                // A busy clerk prepares the next sale while that customer steps up.
                started = Time.time - lastTicket < Game.Config.ClerkSeconds ? lastTicket : Time.time;
                Working = true;
                Pose("IdleCarry");
            }
            // ClerkSeconds is the whole sale, printing included.
            if (Time.time - started < Game.Config.ClerkSeconds - Game.Config.TicketPrintSeconds) return;
            if (desk.TrySell(front.Seat) == TicketSaleResult.Sold) lastTicket = Time.time + Game.Config.TicketPrintSeconds;
            ResetService();
        }
    }
}
