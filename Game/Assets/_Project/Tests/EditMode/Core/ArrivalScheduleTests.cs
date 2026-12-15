using System;
using System.Linq;
using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode.Core
{
    public class ArrivalScheduleTests
    {
        [Test]
        public void Schedule_CountBoundsSortedSpacingAndSeed()
        {
            var config = new GameConfig();
            var a = ArrivalSchedule.Create(24, false, new Random(17), config);
            var b = ArrivalSchedule.Create(24, false, new Random(18), config);
            Assert.AreEqual(24, a.Length);
            Assert.AreEqual(0, a[0]);
            Assert.LessOrEqual(a.Last(), config.SpawnWindowSeconds);
            for (int i = 1; i < a.Length; i++)
                Assert.GreaterOrEqual(a[i] - a[i - 1], config.ArrivalMinimumSeconds - .0001f);
            CollectionAssert.AreEqual(a.OrderBy(t => t), a);
            CollectionAssert.AreNotEqual(a, b);
            CollectionAssert.AreEqual(a, ArrivalSchedule.Create(24, false, new Random(17), config));
            var gaps = a.Skip(1).Select((t, i) => t - a[i]).ToArray();
            Assert.Greater(gaps.Max(), gaps.Min() * 2);
            Assert.IsTrue(gaps.Any(t => t <= config.ArrivalGroupMaxSeconds + .001f));
            Assert.IsTrue(gaps.Any(t => t >= config.ArrivalQuietMinSeconds));
        }

        [Test]
        public void Tutorial_ExactCountSinglesAndIrregularGaps()
        {
            var config = new GameConfig();
            var times = ArrivalSchedule.Create(6, true, new Random(17), config);
            Assert.AreEqual(6, times.Length);
            var gaps = times.Skip(1).Select((t, i) => t - times[i]).ToArray();
            Assert.IsTrue(gaps.All(g => g >= config.ArrivalQuietMinSeconds));
            Assert.Greater(gaps.Max() - gaps.Min(), .1f);
            Assert.LessOrEqual(times.Last(), config.SpawnWindowSeconds);
        }

        [Test]
        public void RandomDemand_StaysWithinThirtyPercentAndSeatCapacity()
        {
            var config = new GameConfig();
            var values = Enumerable.Range(0, 100).Select(seed =>
                Demand.SessionCustomers(10, new Random(seed), config.Seats, config)).ToArray();
            Assert.IsTrue(values.All(n => n >= 7 && n <= 13));
            Assert.Greater(values.Distinct().Count(), 1);
            Assert.AreEqual(1, Demand.SessionCustomers(1, new Random(1), config.Seats, config));
            Assert.LessOrEqual(Demand.SessionCustomers(24, new Random(1), config.Seats, config), 24);
        }

        [Test]
        public void Groups_NeverExceedFourAndHaveQuietGaps_AcrossSeeds()
        {
            var config = new GameConfig();
            for (int seed = 0; seed < 50; seed++)
            {
                var times = ArrivalSchedule.Create(24, false, new Random(seed), config);
                int groupSize = 1;
                bool hadGroup = false;
                for (int i = 1; i < times.Length; i++)
                {
                    float gap = times[i] - times[i - 1];
                    if (gap <= config.ArrivalGroupMaxSeconds + .001f)
                    {
                        groupSize++;
                        hadGroup = true;
                        Assert.LessOrEqual(groupSize, config.ArrivalGroupMax, $"seed {seed}");
                    }
                    else groupSize = 1;
                    Assert.GreaterOrEqual(gap, config.ArrivalMinimumSeconds - .001f);
                }
                Assert.IsTrue(hadGroup, $"seed {seed} should exercise a group");
                Assert.LessOrEqual(times.Last(), config.SpawnWindowSeconds);
            }
        }

        [Test]
        public void ImpossibleWindow_PreservesCountAndMinimumSpacing()
        {
            var config = new GameConfig { SpawnWindowSeconds = 0 };
            var times = ArrivalSchedule.Create(4, false, new Random(1), config);
            Assert.AreEqual(4, times.Length);
            for (int i = 1; i < times.Length; i++)
                Assert.GreaterOrEqual(times[i] - times[i - 1], config.ArrivalMinimumSeconds - .0001f);
        }
    }
}
