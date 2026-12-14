using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class DayLedgerTests
    {
        [Test]
        public void SalesAndBuckets_ProduceExpectedDayTotals()
        {
            var ledger = new DayLedger(new GameConfig());
            for (int i = 0; i < 28; i++) ledger.SellTicket();
            for (int i = 0; i < 13; i++) { ledger.SellPopcorn(); ledger.FillBucket(); }
            Assert.AreEqual(280, ledger.TicketIncome);
            Assert.AreEqual(78, ledger.PopcornIncome);
            Assert.AreEqual(133, ledger.Expenses);
            Assert.AreEqual(225, ledger.Profit);
        }

        [Test]
        public void RefundTicket_ReducesTicketIncomeBy10()
        {
            var ledger = new DayLedger(new GameConfig());
            ledger.SellTicket();
            ledger.RefundTicket();
            Assert.AreEqual(0, ledger.TicketIncome);
            Assert.AreEqual(-120, ledger.Profit);
        }

        [Test]
        public void Ledger_UsesConfiguredPricesAndCosts()
        {
            var ledger = new DayLedger(new GameConfig { TicketPrice = 20, PopcornPrice = 8, DailyCost = 5, BucketCost = 2 });
            ledger.SellTicket(); ledger.SellPopcorn(); ledger.FillBucket();
            Assert.AreEqual(21, ledger.Profit);
        }
    }
}
