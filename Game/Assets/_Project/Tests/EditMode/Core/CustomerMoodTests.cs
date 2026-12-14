using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class CustomerMoodTests
    {
        [Test]
        public void Mood_StartsAt70_FourStars()
        {
            var mood = new CustomerMood(new GameConfig());
            Assert.AreEqual(70, mood.Value);
            Assert.AreEqual(4, mood.Stars);
            Assert.AreEqual(MoodReason.None, mood.StrongestReason);
        }

        [TestCase(0f, 1)]
        [TestCase(19.9f, 1)]
        [TestCase(20f, 2)]
        [TestCase(39.9f, 2)]
        [TestCase(40f, 3)]
        [TestCase(60f, 4)]
        [TestCase(80f, 5)]
        [TestCase(100f, 5)]
        public void Stars_Boundaries(float value, int stars)
        {
            Assert.AreEqual(stars, new CustomerMood(new GameConfig { StartMood = value }).Stars);
        }

        [TestCase(MoodReason.FastTicket, 80f)]
        [TestCase(MoodReason.GotPopcorn, 80f)]
        [TestCase(MoodReason.NoPopcorn, 55f)]
        [TestCase(MoodReason.DirtyHall, 60f)]
        [TestCase(MoodReason.FilmLate, 67f)]
        [TestCase(MoodReason.FastFix, 75f)]
        [TestCase(MoodReason.NeighbourEjected, 60f)]
        public void Apply_UsesBriefEffects(MoodReason reason, float expected)
        {
            var mood = new CustomerMood(new GameConfig());
            mood.Apply(reason);
            Assert.AreEqual(expected, mood.Value);
        }

        [Test]
        public void Suffer_ProjectorFor20Seconds_Loses10()
        {
            var mood = new CustomerMood(new GameConfig());
            mood.Suffer(MoodReason.ProjectorBroken, 20);
            Assert.AreEqual(60, mood.Value);
        }

        [Test]
        public void Value_NeverLeaves0To100()
        {
            var mood = new CustomerMood(new GameConfig());
            for (int i = 0; i < 20; i++) mood.Apply(MoodReason.FastTicket);
            Assert.AreEqual(100, mood.Value);
            mood.Suffer(MoodReason.SpillNearby, 1000);
            Assert.AreEqual(0, mood.Value);
        }

        [Test]
        public void StrongestReason_ReturnsLargestTotalImpact()
        {
            var mood = new CustomerMood(new GameConfig());
            mood.Apply(MoodReason.FastTicket);
            for (int i = 0; i < 4; i++) mood.Suffer(MoodReason.PhoneNearby, 10);
            Assert.AreEqual(MoodReason.PhoneNearby, mood.StrongestReason);
        }

        [TestCase(MoodReason.QueueTooLong)]
        [TestCase(MoodReason.EjectedUnfairly)]
        [TestCase(MoodReason.EjectedPhone)]
        public void ForceOneStar_OverridesLaterApply(MoodReason reason)
        {
            var mood = new CustomerMood(new GameConfig());
            mood.ForceOneStar(reason);
            for (int i = 0; i < 20; i++) mood.Apply(MoodReason.GotPopcorn);
            mood.Suffer(MoodReason.PhoneNearby, 1000);
            Assert.AreEqual(1, mood.Stars);
            Assert.AreEqual(reason, mood.StrongestReason);
        }

        [Test]
        public void Mood_UsesConfiguredEffectsAndStarLimits()
        {
            var mood = new CustomerMood(new GameConfig
            {
                StartMood = 30, FastTicketBonus = 3, SufferPerSecond = 2,
                MoodMaximum = 32, StarThresholds = new float[] { 10, 20, 30, 31 }
            });
            mood.Apply(MoodReason.FastTicket);
            Assert.AreEqual(32, mood.Value);
            Assert.AreEqual(5, mood.Stars);
            mood.Suffer(MoodReason.PhoneNearby, 2);
            Assert.AreEqual(28, mood.Value);
            Assert.AreEqual(3, mood.Stars);
        }
    }
}
