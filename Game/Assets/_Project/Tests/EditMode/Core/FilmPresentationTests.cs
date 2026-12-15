using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class FilmPresentationTests
    {
        [Test]
        public void HallAudio_FoyerIsAtMostQuarterOfHallCentre_AndApproachIsAudible()
        {
            var c = new GameConfig();
            Assert.AreEqual(3, c.AudioMinDistance);
            Assert.AreEqual(30, c.AudioMaxDistance);
            float centre = FilmPresentation.AudioLevel(8, false, c);
            Assert.LessOrEqual(FilmPresentation.AudioLevel(10, true, c), centre * .25f);
            Assert.Greater(FilmPresentation.AudioLevel(3, false, c),
                FilmPresentation.AudioLevel(20, false, c) * 2);
            Assert.Greater(FilmPresentation.AudioLevel(25, false, c), .1f);
        }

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
