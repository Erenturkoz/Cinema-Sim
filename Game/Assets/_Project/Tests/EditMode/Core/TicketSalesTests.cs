using System;
using Cinema.Core;
using NUnit.Framework;
namespace Cinema.Tests.EditMode.Core
{
    public class TicketSalesTests
    {
        [Test] public void HeldSeat_IsExclusiveStableAndSeeded()
        {
            var a = new TicketSales(24); var b = new TicketSales(24);
            var r = new Random(17); var s = new Random(17);
            int held = a.Hold(1, r);
            Assert.AreEqual(b.Hold(1, s), held);
            Assert.AreEqual(held, a.Hold(1, r));
            Assert.AreNotEqual(held, a.Hold(2, r));
            Assert.AreEqual(b.Hold(2, s), a.SeatFor(2));
        }
        [Test] public void RightWrongSoldAndRelease_AreSharedRules()
        {
            var sales = new TicketSales(3); var r = new Random(3);
            int one = sales.Hold(1, r), two = sales.Hold(2, r);
            Assert.AreEqual(TicketSaleResult.WrongSeat, sales.TrySell(1, two));
            Assert.AreEqual(0, sales.SoldCount);
            Assert.AreEqual(TicketSaleResult.Sold, sales.TrySell(1, one));
            Assert.AreEqual(TicketSaleResult.AlreadySold, sales.TrySell(2, one));
            Assert.AreEqual(TicketSaleResult.AlreadySold, sales.TrySell(1, one));
            Assert.AreEqual(1, sales.SoldCount);
            sales.Release(2); Assert.AreEqual(-1, sales.SeatFor(2));
            sales.Release(1); Assert.AreEqual(0, sales.SoldCount);
            Assert.AreEqual(TicketSaleResult.NoCustomer, sales.TrySell(2, two));
        }
        [Test] public void FullHouseAndInvalidSeats_DoNotSell()
        {
            var sales = new TicketSales(1); var r = new Random(1);
            Assert.AreEqual(0, sales.Hold(1, r)); Assert.AreEqual(-1, sales.Hold(2, r));
            Assert.AreEqual(TicketSaleResult.InvalidSeat, sales.TrySell(1, -1));
            Assert.AreEqual(TicketSaleResult.InvalidSeat, sales.TrySell(1, 1));
        }
        [Test] public void WrongSeat_HasOwnPenaltyAndReviewReason()
        {
            var mood = new CustomerMood(new GameConfig()); float before = mood.Value;
            mood.Apply(MoodReason.WrongSeat); Assert.AreEqual(before - 5, mood.Value);
            Assert.AreEqual(MoodReason.WrongSeat, mood.StrongestReason);
            mood.Apply(MoodReason.WrongSeat); Assert.AreEqual(before - 10, mood.Value);
        }
    }
}
