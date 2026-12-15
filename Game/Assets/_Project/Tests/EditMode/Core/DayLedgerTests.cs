using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class DayLedgerTests
    {
        [Test]
        public void WagesAndDirt_AreIncludedInExpenses_UsingConfiguredCleaningCost()
        {
            var ledger = new DayLedger(new GameConfig { NightCleaningCostPerDirt = 7 });
            ledger.PayWages(80);
            ledger.PayWages(60);
            ledger.ChargeDirt(2);
            ledger.ChargeDirt(1);
            Assert.AreEqual(140, ledger.Wages);
            Assert.AreEqual(21, ledger.NightCleaning);
            Assert.AreEqual(281, ledger.Expenses);
            Assert.AreEqual(-281, ledger.Profit);
        }

        [Test]
        public void SneakedIn_CountsOnlyForThisDayWithoutChangingMoney()
        {
            var config = new GameConfig();
            var ledger = new DayLedger(config);
            int profit = ledger.Profit;
            ledger.RecordSneaker();
            ledger.RecordSneaker();
            Assert.AreEqual(2, ledger.Sneakers);
            Assert.AreEqual(profit, ledger.Profit);
            Assert.Zero(new DayLedger(config).Sneakers);
        }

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
