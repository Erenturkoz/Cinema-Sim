using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class FilmPresentationTests
    {
        [TestCase(0, 0, false)]
        [TestCase(119, 2, false)]
        [TestCase(120, 2, true)]
        [TestCase(160, 2, true)]
        public void Applause_RequiresSeatedAverageOf60(float total, int count, bool expected)
            => Assert.AreEqual(expected, FilmPresentation.ShouldApplaud(total, count, new GameConfig()));

        [Test]
        public void Applause_UsesConfig()
            => Assert.IsFalse(FilmPresentation.ShouldApplaud(120, 2, new GameConfig { ApplauseMoodThreshold = 61 }));
    }
}
