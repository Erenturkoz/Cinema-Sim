using System;
using System.Collections.Generic;
using System.Linq;
using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class ProblemDirectorTests
    {
        private static List<(float time, ProblemType type)> Run(ProblemDirector director, int day, int session)
        {
            director.BeginFilm(day, session);
            var starts = new List<(float time, ProblemType type)>();
            for (int quarter = 0; quarter <= 600; quarter++)
            {
                float time = quarter / 4f;
                var problem = director.Tick(time, 0);
                if (problem.HasValue) starts.Add((time, problem.Value));
            }
            return starts;
        }

        [Test]
        public void Film_CountsBySession_2_3_4_AndTimesAndProjectorLimits()
        {
            for (int seed = 0; seed < 200; seed++)
            for (int session = 0; session < 3; session++)
            {
                var director = new ProblemDirector(new GameConfig(), new Random(seed));
                var starts = Run(director, 2, session);
                Assert.AreEqual(session + 2, starts.Count, $"seed={seed}, session={session}");
                Assert.LessOrEqual(starts.Count(p => p.type == ProblemType.Projector), 1);
                for (int i = 0; i < starts.Count; i++)
                {
                    Assert.That(starts[i].time, Is.InRange(15f, 135f));
                    if (i > 0) Assert.GreaterOrEqual(starts[i].time - starts[i - 1].time, 15f);
                }
            }
        }

        [Test]
        public void Day1Session0_IsExactlyOneSpillAndOnePhone()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var starts = Run(new ProblemDirector(new GameConfig(), new Random(seed)), 1, 0);
                CollectionAssert.AreEquivalent(new[] { ProblemType.Spill, ProblemType.Phone }, starts.Select(p => p.type));
            }
        }

        [Test]
        public void Tick_WhenTwoActive_HoldsProblemUntilOneCloses_AndKeepsGap()
        {
            var director = new ProblemDirector(new GameConfig(), new Random(5));
            director.BeginFilm(1, 0);
            Assert.IsNull(director.Tick(100, 2));
            Assert.IsNotNull(director.Tick(100, 1));
            Assert.IsNull(director.Tick(100, 0));
            Assert.IsNull(director.Tick(114.99f, 0));
            Assert.IsNotNull(director.Tick(135, 0));
        }

        [Test]
        public void Tick_DelayedPolling_StillKeepsGapBetweenStarts()
        {
            var director = new ProblemDirector(new GameConfig(), new Random(5));
            director.BeginFilm(1, 0);
            Assert.IsNotNull(director.Tick(110, 0));
            Assert.IsNull(director.Tick(110, 0));
            Assert.IsNull(director.Tick(124.99f, 0));
            Assert.IsNotNull(director.Tick(135, 0));
        }

        [Test]
        public void Tick_HeldProblemPast135_IsDropped_AndBeginFilmResets()
        {
            var director = new ProblemDirector(new GameConfig(), new Random(5));
            director.BeginFilm(1, 0);
            Assert.IsNull(director.Tick(135, 2));
            Assert.IsNull(director.Tick(135.25f, 0));
            Assert.IsNull(director.Tick(150, 0));
            Assert.AreEqual(2, Run(director, 1, 0).Count);
        }

        [Test]
        public void WarnSucceeds_Seeded10000Draws_RateBetween067And073()
        {
            var director = new ProblemDirector(new GameConfig(), new Random(731));
            int successes = 0;
            for (int i = 0; i < 10000; i++) if (director.WarnSucceeds()) successes++;
            Assert.That(successes / 10000f, Is.InRange(.67f, .73f));
        }

        [Test]
        public void PhoneResumeDelay_StaysBetween10And20()
        {
            var director = new ProblemDirector(new GameConfig(), new Random(9));
            for (int i = 0; i < 10000; i++) Assert.That(director.PhoneResumeDelay(), Is.InRange(10f, 20f));
        }

        [Test]
        public void Director_UsesConfiguredTimingProbabilityAndCapacity()
        {
            var config = new GameConfig
            {
                FilmSeconds = 80, FilmEdge = 10, ProblemGap = 20, MaxActiveProblems = 1,
                ProblemsPerFilm = new[] { 2, 2, 2 }, WarnSuccessProbability = 0,
                PhoneResumeMinSeconds = 3, PhoneResumeMaxSeconds = 4
            };
            var director = new ProblemDirector(config, new Random(7));
            director.BeginFilm(2, 0);
            Assert.IsNull(director.Tick(9, 0));
            Assert.IsNull(director.Tick(50, 1));
            Assert.IsNotNull(director.Tick(50, 0));
            Assert.IsNull(director.Tick(69.75f, 0));
            Assert.IsNotNull(director.Tick(70, 0));
            Assert.IsFalse(director.WarnSucceeds());
            config.WarnSuccessProbability = 1;
            Assert.IsTrue(director.WarnSucceeds());
            Assert.That(director.PhoneResumeDelay(), Is.InRange(3f, 4f));
        }
    }
}
