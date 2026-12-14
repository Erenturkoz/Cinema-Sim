using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class DemandTests
    {
        [TestCase(10, 3f, 10)]
        [TestCase(10, 5f, 13)]
        [TestCase(10, 1f, 7)]
        [TestCase(40, 5f, 24)]
        [TestCase(0, 3f, 1)]
        [TestCase(10, 4f, 12)]
        [TestCase(10, 2f, 9)]
        public void CustomersFor_RoundsAwayFromZeroAndClamps(int baseCount, float stars, int expected)
        {
            Assert.AreEqual(expected, Demand.CustomersFor(baseCount, stars, new GameConfig()));
        }

        [Test]
        public void CustomersFor_UsesConfiguration()
        {
            Assert.AreEqual(15, Demand.CustomersFor(10, 5, new GameConfig { DemandPerStar = .25f, Seats = 16 }));
        }
    }
}
