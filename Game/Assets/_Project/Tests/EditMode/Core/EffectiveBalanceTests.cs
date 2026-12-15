using System;
using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class EffectiveBalanceTests
    {
        [Test]
        public void Rules_UseSuppliedValues_AndKeepThemForTheirLifetime()
        {
            var config = new GameConfig();
            var fill = new PopcornFill(config, 1.5f);
            Assert.IsFalse(fill.Tick(1.5f));
            Assert.IsTrue(fill.IsFull);
            Assert.AreEqual(1, fill.Fill);
            Assert.IsFalse(fill.Tick(.375f));
            Assert.IsTrue(fill.Tick(.01f));
            var repair = new RepairGame(config, 2);
            repair.Tick((float)(.5 / config.RepairNeedleSpeed));
            Assert.IsTrue(repair.Press());
            Assert.IsFalse(repair.IsDone);
            Assert.IsTrue(repair.Press());
            Assert.IsTrue(repair.IsDone);
            Assert.AreEqual(75, new CustomerMood(config, 75).Value);
            Assert.AreEqual(3, config.PopcornFillSeconds);
            Assert.AreEqual(3, config.RepairRequiredHits);
            Assert.AreEqual(70, config.StartMood);
        }

        [Test]
        public void ProjectorWeight_HalfWeight_HasAboutHalfTheShare()
        {
            // One problem per film measures the choice without the one-projector cap.
            var config = new GameConfig { ProblemsPerFilm = new[] { 1 } };
            int baseline = 0, upgraded = 0;
            const int films = 20000;
            for (int seed = 0; seed < films; seed++)
            {
                baseline += Projector(config, seed, 1);
                upgraded += Projector(config, seed, config.SturdyProjectorProblemWeightMultiplier);
            }
            Assert.That(baseline / (float)films, Is.InRange(.31f, .35f));
            Assert.That(upgraded / (float)films, Is.InRange(.15f, .185f));
            Assert.That(upgraded / (float)baseline, Is.InRange(.45f, .55f));
        }

        private static int Projector(GameConfig config, int seed, float weight)
        {
            var director = new ProblemDirector(config, new Random(seed), weight);
            director.BeginFilm(2, 0);
            return director.Tick(135, 0) == ProblemType.Projector ? 1 : 0;
        }
    }
}
