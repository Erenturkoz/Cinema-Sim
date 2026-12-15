using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class PopcornFillTests
    {
        [Test]
        public void Popcorn_FullAt3s()
        {
            var fill = new PopcornFill(new GameConfig());
            Assert.AreEqual(0, fill.Fill);
            fill.Tick(2);
            Assert.IsFalse(fill.IsFull);
            fill.Tick(1);
            Assert.AreEqual(1, fill.Fill);
            Assert.IsTrue(fill.IsFull);
        }

        [Test]
        public void Popcorn_OverflowsExactlyOnce()
        {
            var fill = new PopcornFill(new GameConfig());
            Assert.IsFalse(fill.Tick(3.75f));
            Assert.AreEqual(1.25f, fill.Fill);
            Assert.IsTrue(fill.Tick(.25f));
            Assert.IsFalse(fill.Tick(1000));
        }

        [Test]
        public void Popcorn_ResetEmpties_AndAllowsAnotherOverflow()
        {
            var fill = new PopcornFill(new GameConfig());
            Assert.IsTrue(fill.Tick(100));
            fill.Reset();
            Assert.AreEqual(0, fill.Fill);
            Assert.IsFalse(fill.IsFull);
            Assert.IsTrue(fill.Tick(100));
        }

        [Test]
        public void Popcorn_UsesConfiguredTimesAndOverflowLevel()
        {
            var fill = new PopcornFill(new GameConfig { PopcornFillSeconds = 2, PopcornOverflowFill = 1.5f });
            Assert.IsFalse(fill.Tick(2));
            Assert.IsTrue(fill.IsFull);
            Assert.IsFalse(fill.Tick(1));
            Assert.IsTrue(fill.Tick(.25f));
        }
    }
}
