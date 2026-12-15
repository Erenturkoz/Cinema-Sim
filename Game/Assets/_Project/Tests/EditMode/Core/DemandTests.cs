using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class DemandTests
    {
        [Test]
        public void ExplicitSeats_ControlBothDemandCaps()
        {
            var config = new GameConfig();
            Assert.AreEqual(30, Demand.CustomersFor(100, 5, 30, config));
            Assert.AreEqual(24, Demand.CustomersFor(100, 5, config.Seats, config));
            Assert.AreEqual(30, Demand.SessionCustomers(100, new System.Random(1), 30, config));
            Assert.AreEqual(24, Demand.SessionCustomers(100, new System.Random(1), config.Seats, config));
        }

        [TestCase(10, 3f, 10)]
        [TestCase(10, 5f, 13)]
        [TestCase(10, 1f, 7)]
        [TestCase(40, 5f, 24)]
        [TestCase(0, 3f, 1)]
        [TestCase(10, 4f, 12)]
        [TestCase(10, 2f, 9)]
        public void CustomersFor_RoundsAwayFromZeroAndClamps(int baseCount, float stars, int expected)
        {
            var config = new GameConfig();
            Assert.AreEqual(expected, Demand.CustomersFor(baseCount, stars, config.Seats, config));
        }

        [TestCase(1, 0, 24, 0, 0, false)]
        [TestCase(1, 1, 10, 10, 0, false)]
        [TestCase(1, 1, 11, 10, .599, true)]
        [TestCase(1, 1, 11, 10, .60, false)]
        [TestCase(2, 0, 1, 0, .5, true)]
        public void Sneaker_RespectsTutorialCapacityAndChance(int day, int session, int free, int expected, double roll, bool allowed)
        {
            Assert.AreEqual(allowed, Demand.AllowSneaker(day, session, free, expected, () => roll, new GameConfig()));
        }

        [Test]
        public void CustomersFor_UsesConfiguration()
        {
            var config = new GameConfig { DemandPerStar = .25f, Seats = 16 };
            Assert.AreEqual(15, Demand.CustomersFor(10, 5, config.Seats, config));
        }
    }
}
