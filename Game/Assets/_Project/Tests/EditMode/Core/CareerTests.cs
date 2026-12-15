using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class CareerTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void LoadedUpgradesApplyBeforeTheMenuContinues(bool summary)
        {
            var config = new GameConfig();
            var career = Career.FromSave(new SaveData
            {
                AtDayEnd = summary, Upgrades = new[] { "FifthRow", "Sign" }
            }, config);
            Assert.AreEqual(config.Seats + config.FifthRowSeats, new Balance(config, career).Seats);
            Assert.IsTrue(career.IsActive(Upgrade.Sign));
        }

        private static Career Fund(GameConfig config, int cash)
        {
            var career = new Career(config);
            career.BeginDay();
            career.EndDay(cash, 4);
            return career;
        }

        [Test]
        public void NewCareer_StartsWithNoCashOrOwnership()
        {
            var config = new GameConfig();
            var career = new Career(config);
            Assert.AreEqual(1, career.Day);
            Assert.Zero(career.Cash);
            Assert.AreEqual(config.NeutralStars, career.PreviousAverage);
            Assert.IsFalse(career.Owns(Upgrade.FastPopcorn));
            Assert.IsFalse(career.IsHired(StaffRole.Clerk));
            Assert.IsFalse(career.WorksToday(StaffRole.Clerk));
        }

        [TestCase(299, false, 299, 1)]
        [TestCase(300, true, 0, 0)]
        public void Purchase_RequiresFullPriceAndCannotRepeat(int cash, bool bought, int remaining, int missing)
        {
            var career = Fund(new GameConfig(), cash);
            Assert.AreEqual(300, career.PriceOf(Upgrade.FastPopcorn));
            Assert.AreEqual(missing, career.MissingFor(Upgrade.FastPopcorn));
            Assert.AreEqual(bought, career.TryBuy(Upgrade.FastPopcorn));
            Assert.AreEqual(remaining, career.Cash);
            Assert.AreEqual(bought, career.Owns(Upgrade.FastPopcorn));
            Assert.IsFalse(career.TryBuy(Upgrade.FastPopcorn));
        }

        [Test]
        public void EndDay_IsAppliedOnceAndLossCannotMakeCashNegative()
        {
            var career = Fund(new GameConfig(), 100);
            career.EndDay(100, 1);
            Assert.AreEqual(100, career.Cash);
            Assert.AreEqual(4, career.PreviousAverage);
            career.NextDay();
            Assert.AreEqual(2, career.Day);
            career.BeginDay();
            career.EndDay(-200, 2);
            Assert.Zero(career.Cash);
            Assert.AreEqual(2, career.PreviousAverage);
        }

        [TestCase(100, true, false, 80, 20)]
        [TestCase(60, false, true, 60, 0)]
        [TestCase(140, true, true, 140, 0)]
        public void Wages_ArePaidOnceInPriorityOrder(int cash, bool clerk, bool cleaner, int paid, int remaining)
        {
            var career = Fund(new GameConfig(), cash);
            career.SetHired(StaffRole.Clerk, true);
            career.SetHired(StaffRole.Cleaner, true);
            Assert.IsFalse(career.WorksToday(StaffRole.Clerk));
            career.NextDay();
            Assert.AreEqual(paid, career.BeginDay());
            Assert.AreEqual(remaining, career.Cash);
            Assert.AreEqual(clerk, career.WorksToday(StaffRole.Clerk));
            Assert.AreEqual(cleaner, career.WorksToday(StaffRole.Cleaner));
            Assert.Zero(career.BeginDay());
            Assert.AreEqual(remaining, career.Cash);
            Assert.IsTrue(career.IsHired(StaffRole.Clerk));
            Assert.IsTrue(career.IsHired(StaffRole.Cleaner));
        }

        [Test]
        public void AbsentHelper_ReturnsWhenFunded_AndDismissalWaitsForMorning()
        {
            var career = new Career(new GameConfig());
            career.SetHired(StaffRole.Cleaner, true);
            Assert.Zero(career.BeginDay());
            Assert.IsFalse(career.WorksToday(StaffRole.Cleaner));
            career.EndDay(60, 3);
            career.NextDay();
            Assert.AreEqual(60, career.BeginDay());
            career.EndDay(0, 3);
            career.SetHired(StaffRole.Cleaner, false);
            Assert.IsFalse(career.IsHired(StaffRole.Cleaner));
            Assert.IsTrue(career.WorksToday(StaffRole.Cleaner));
            career.NextDay();
            Assert.Zero(career.BeginDay());
            Assert.IsFalse(career.WorksToday(StaffRole.Cleaner));
        }

        [Test]
        public void RealLedger_ReportsWagesButCareerDoesNotDeductThemTwice()
        {
            var config = new GameConfig();
            var career = Fund(config, 200);
            career.SetHired(StaffRole.Clerk, true);
            career.NextDay();
            var ledger = new DayLedger(config);
            ledger.PayWages(career.BeginDay());
            for (int i = 0; i < 30; i++) ledger.SellTicket();
            ledger.ChargeDirt(2);
            Assert.AreEqual(80, ledger.Wages);
            Assert.AreEqual(90, ledger.Profit);
            Assert.AreEqual(120, career.Cash, "In-progress profit is not cash.");
            career.EndDay(ledger.Profit + ledger.Wages, 5);
            Assert.AreEqual(290, career.Cash);
            career.EndDay(ledger.Profit + ledger.Wages, 5);
            Assert.AreEqual(290, career.Cash);
        }

        [Test]
        public void HiringAfterBeginDay_CannotWorkWithoutPayingAtTheNextMorning()
        {
            var career = Fund(new GameConfig(), 1000);
            career.NextDay();
            Assert.Zero(career.BeginDay());
            career.SetHired(StaffRole.Clerk, true);
            Assert.IsTrue(career.IsHired(StaffRole.Clerk));
            Assert.IsFalse(career.WorksToday(StaffRole.Clerk));
            Assert.Zero(career.BeginDay());
            Assert.IsFalse(career.WorksToday(StaffRole.Clerk));
            Assert.AreEqual(1000, career.Cash);
            career.EndDay(0, 3);
            career.NextDay();
            Assert.AreEqual(80, career.BeginDay());
            Assert.IsTrue(career.WorksToday(StaffRole.Clerk));
            Assert.AreEqual(920, career.Cash);
        }

        [Test]
        public void OwnedUpgrade_CannotBePurchasedAgainEvenWithEnoughCash()
        {
            var career = Fund(new GameConfig(), 1000);
            Assert.IsTrue(career.TryBuy(Upgrade.FastPopcorn));
            Assert.AreEqual(700, career.Cash);
            Assert.IsFalse(career.TryBuy(Upgrade.FastPopcorn));
            Assert.AreEqual(700, career.Cash);
        }

        [Test]
        public void PricesAndWages_UseConfig()
        {
            var config = new GameConfig { FastPopcornPrice = 7, SignPrice = 8,
                SturdyProjectorPrice = 9, ComfySeatsPrice = 10, FifthRowPrice = 11,
                ClerkWage = 12, CleanerWage = 13 };
            var career = Fund(config, 100);
            CollectionAssert.AreEqual(new[] { 7, 8, 9, 10, 11 }, new[] {
                career.PriceOf(Upgrade.FastPopcorn), career.PriceOf(Upgrade.Sign),
                career.PriceOf(Upgrade.SturdyProjector), career.PriceOf(Upgrade.ComfySeats),
                career.PriceOf(Upgrade.FifthRow) });
            Assert.AreEqual(12, career.WageOf(StaffRole.Clerk));
            Assert.AreEqual(13, career.WageOf(StaffRole.Cleaner));
        }
    }
}
