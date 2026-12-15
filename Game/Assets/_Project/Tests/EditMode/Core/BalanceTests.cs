using System;
using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class BalanceTests
    {
        [Test]
        public void BaseValues_AndAllEffects_ActivateOnlyAtBeginDay_WithoutMutatingConfig()
        {
            var config = new GameConfig();
            var fields = typeof(GameConfig).GetFields();
            var before = Array.ConvertAll(fields, field => field.GetValue(config) is Array array
                ? array.Clone() : field.GetValue(config));
            var career = new Career(config);
            var balance = new Balance(config, career);
            career.BeginDay();
            career.EndDay(10000, 3);
            Assert.AreEqual(3, balance.PopcornFillSeconds);
            Assert.AreEqual(24, balance.Seats);
            Assert.AreEqual(70, balance.StartMood);
            Assert.AreEqual(3, balance.RepairRequiredHits);
            Assert.AreEqual(1, balance.ProjectorProblemWeight);
            Assert.AreEqual(10, balance.BaseCustomers(1));
            CollectionAssert.AreEqual(new[] { 300, 450, 600, 900, 1200 }, Array.ConvertAll(
                (Upgrade[])Enum.GetValues(typeof(Upgrade)), career.PriceOf));
            foreach (Upgrade upgrade in Enum.GetValues(typeof(Upgrade))) Assert.IsTrue(career.TryBuy(upgrade));
            Assert.AreEqual(10, balance.BaseCustomers(1));
            Assert.AreEqual(24, balance.Seats);
            Assert.AreEqual(3, balance.PopcornFillSeconds);
            Assert.AreEqual(70, balance.StartMood);
            Assert.AreEqual(3, balance.RepairRequiredHits);
            Assert.AreEqual(1, balance.ProjectorProblemWeight);
            Assert.AreEqual(6, balance.BaseCustomers(0), "Tutorial session remains six.");
            career.BeginDay();
            Assert.AreEqual(24, balance.Seats, "Repeated BeginDay cannot activate tonight's purchases.");
            career.NextDay();
            Assert.AreEqual(24, balance.Seats);
            career.BeginDay();
            Assert.AreEqual(1.5f, balance.PopcornFillSeconds);
            Assert.AreEqual(30, balance.Seats);
            Assert.AreEqual(75, balance.StartMood);
            Assert.AreEqual(2, balance.RepairRequiredHits);
            Assert.AreEqual(.4f, balance.ProjectorProblemWeight);
            Assert.AreEqual(15, balance.BaseCustomers(0));
            Assert.AreEqual(19, balance.BaseCustomers(1));
            Assert.AreEqual(23, balance.BaseCustomers(2));
            Assert.AreEqual(25, Demand.CustomersFor(balance.BaseCustomers(1), 5, balance.Seats, config),
                "Customer bonuses apply before the star multiplier.");
            Assert.AreEqual(30, Demand.CustomersFor(100, 5, balance.Seats, config));
            for (int i = 0; i < fields.Length; i++) Assert.AreEqual(before[i], fields[i].GetValue(config), fields[i].Name);
        }

        [TestCase(Upgrade.FastPopcorn)]
        [TestCase(Upgrade.Sign)]
        [TestCase(Upgrade.SturdyProjector)]
        [TestCase(Upgrade.ComfySeats)]
        [TestCase(Upgrade.FifthRow)]
        public void IndividualUpgrade_UsesConfiguredEffect(Upgrade upgrade)
        {
            var config = new GameConfig { PopcornFillSeconds = 9, FastPopcornFillSeconds = 2,
                SignBaseCustomers = 4, FifthRowBaseCustomers = 7, FifthRowSeats = 8,
                Seats = 40, StartMood = 60, ComfySeatsStartMood = 88,
                RepairRequiredHits = 5, SturdyProjectorRepairRequiredHits = 1,
                ProjectorProblemWeight = 3, SturdyProjectorProblemWeightMultiplier = .25f };
            var career = new Career(config);
            career.BeginDay();
            career.EndDay(10000, 3);
            career.TryBuy(upgrade);
            career.NextDay();
            career.BeginDay();
            var balance = new Balance(config, career);
            Assert.AreEqual(upgrade == Upgrade.FastPopcorn ? 2 : 9, balance.PopcornFillSeconds);
            Assert.AreEqual(upgrade == Upgrade.Sign ? 14 : upgrade == Upgrade.FifthRow ? 17 : 10, balance.BaseCustomers(1));
            Assert.AreEqual(upgrade == Upgrade.FifthRow ? 48 : 40, balance.Seats);
            Assert.AreEqual(upgrade == Upgrade.ComfySeats ? 88 : 60, balance.StartMood);
            Assert.AreEqual(upgrade == Upgrade.SturdyProjector ? 1 : 5, balance.RepairRequiredHits);
            Assert.AreEqual(upgrade == Upgrade.SturdyProjector ? .75f : 3, balance.ProjectorProblemWeight);
        }
    }
}
