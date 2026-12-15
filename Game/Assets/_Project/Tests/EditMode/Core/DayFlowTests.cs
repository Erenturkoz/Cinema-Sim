using System.Collections.Generic;
using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class DayFlowTests
    {
        [Test]
        public void RestoredSummary_StartsFollowingDayWithoutReplayingSessions()
        {
            var flow = new DayFlow(new GameConfig(), 7, true);
            Assert.AreEqual(7, flow.Day);
            Assert.AreEqual(DayPhase.Summary, flow.Phase);
            flow.StartNextDay();
            Assert.AreEqual(8, flow.Day);
            Assert.AreEqual(0, flow.Session);
            Assert.AreEqual(0, flow.Elapsed);
            Assert.AreEqual(DayPhase.BoxOffice, flow.Phase);
        }

        [Test]
        public void FilmAdvanced_IncludesLastSliceBeforeCleanupOnly()
        {
            var flow = new DayFlow(new GameConfig());
            var slices = new List<float>();
            flow.FilmAdvanced += dt =>
            {
                Assert.AreEqual(DayPhase.Film, flow.Phase);
                slices.Add(dt);
            };
            flow.Tick(5);
            flow.TryStartFilm();
            flow.Tick(149);
            flow.Tick(10);
            CollectionAssert.AreEqual(new[] { 149f, 1f }, slices);
        }

        [Test]
        public void NewDay_StartsAtDay1Session0BoxOffice()
        {
            var flow = new DayFlow(new GameConfig());
            Assert.AreEqual(1, flow.Day);
            Assert.AreEqual(0, flow.Session);
            Assert.AreEqual(DayPhase.BoxOffice, flow.Phase);
            Assert.AreEqual(0, flow.Elapsed);
        }

        [Test]
        public void BoxOffice_After500Seconds_IsStillBoxOffice()
        {
            var flow = new DayFlow(new GameConfig());
            flow.Tick(500);
            Assert.AreEqual(DayPhase.BoxOffice, flow.Phase);
            Assert.AreEqual(500, flow.Elapsed);
        }

        [Test]
        public void FilmLateTick_FiresAt100And110Seconds()
        {
            var flow = new DayFlow(new GameConfig());
            int ticks = 0;
            flow.FilmLateTick += () => ticks++;
            flow.Tick(99);
            Assert.AreEqual(0, ticks);
            flow.Tick(1);
            Assert.AreEqual(1, ticks);
            flow.Tick(10);
            Assert.AreEqual(2, ticks);
            flow.Tick(30);
            Assert.AreEqual(5, ticks);
        }

        [Test]
        public void TryStartFilm_At20Seconds_ReturnsTrueAndPhaseFilm()
        {
            var flow = new DayFlow(new GameConfig());
            flow.Tick(20);
            Assert.IsTrue(flow.TryStartFilm());
            Assert.AreEqual(DayPhase.Film, flow.Phase);
            Assert.AreEqual(0, flow.Elapsed);
            Assert.IsFalse(flow.TryStartFilm());
        }

        [Test]
        public void Film_After150_GoesCleanup_After60_GoesBoxOfficeSession1()
        {
            var flow = new DayFlow(new GameConfig());
            flow.TryStartFilm();
            flow.Tick(150);
            Assert.AreEqual(DayPhase.Cleanup, flow.Phase);
            flow.Tick(60);
            Assert.AreEqual(DayPhase.BoxOffice, flow.Phase);
            Assert.AreEqual(1, flow.Session);
        }

        [Test]
        public void ThirdCleanupEnds_GoesSummary_AndTickKeepsSummary()
        {
            var flow = new DayFlow(new GameConfig());
            for (int i = 0; i < 3; i++)
            {
                flow.TryStartFilm();
                flow.Tick(210);
            }
            Assert.AreEqual(DayPhase.Summary, flow.Phase);
            Assert.AreEqual(2, flow.Session);
            flow.Tick(1000);
            Assert.AreEqual(DayPhase.Summary, flow.Phase);
            flow.StartNextDay();
            Assert.AreEqual(2, flow.Day);
            Assert.AreEqual(0, flow.Session);
            Assert.AreEqual(DayPhase.BoxOffice, flow.Phase);
            Assert.AreEqual(0, flow.Elapsed);
        }

        [Test]
        public void Tick_WithHugeDt_FiresEachPhaseOnce_AndCarriesRemainder()
        {
            var flow = new DayFlow(new GameConfig());
            flow.TryStartFilm();
            var phases = new List<DayPhase>();
            int lateTicks = 0;
            flow.PhaseChanged += phases.Add;
            flow.FilmLateTick += () => lateTicks++;
            flow.Tick(1000);
            CollectionAssert.AreEqual(new[] { DayPhase.Cleanup, DayPhase.BoxOffice }, phases);
            Assert.AreEqual(790, flow.Elapsed);
            Assert.AreEqual(70, lateTicks);
        }

        [Test]
        public void ConfiguredDurations_AreUsed_AndStartNextDayOnlyWorksAtSummary()
        {
            var flow = new DayFlow(new GameConfig { FilmSeconds = 2, CleanupSeconds = 3 });
            flow.StartNextDay();
            Assert.AreEqual(1, flow.Day);
            flow.TryStartFilm();
            flow.Tick(4);
            Assert.AreEqual(DayPhase.Cleanup, flow.Phase);
            Assert.AreEqual(2, flow.Elapsed);
            flow.Tick(1);
            Assert.AreEqual(DayPhase.BoxOffice, flow.Phase);
        }
    }
}
