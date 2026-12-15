using System;
using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class SaveDataTests
    {
        [Test]
        public void CareerRoundTrip_KeepsDayCashAverageOwnershipAndHiring()
        {
            var config = new GameConfig();
            var career = new Career(config);
            career.BeginDay();
            career.EndDay(2000, 4.5f);
            career.TryBuy(Upgrade.FastPopcorn);
            career.TryBuy(Upgrade.Sign);
            career.SetHired(StaffRole.Clerk, true);
            var save = career.ToSave();
            Assert.AreEqual(SaveData.CurrentVersion, save.Version);
            Assert.AreEqual(1, save.Day);
            Assert.AreEqual(1250, save.Cash);
            Assert.AreEqual(4.5f, save.PreviousAverage);
            CollectionAssert.AreEquivalent(new[] { "FastPopcorn", "Sign" }, save.Upgrades);
            CollectionAssert.AreEqual(new[] { "Clerk" }, save.Staff);
            Assert.IsTrue(save.AtDayEnd);
            Assert.NotNull(save.HintsSeen);
            Assert.NotNull(save.DayEnd);
            var restored = Career.FromSave(save, config);
            Assert.AreEqual(save.Day, restored.Day);
            Assert.AreEqual(save.Cash, restored.Cash);
            Assert.AreEqual(save.PreviousAverage, restored.PreviousAverage);
            Assert.IsTrue(restored.Owns(Upgrade.Sign));
            Assert.IsTrue(restored.IsHired(StaffRole.Clerk));
            Assert.AreEqual(config.FastPopcornFillSeconds, new Balance(config, restored).PopcornFillSeconds);
            restored.EndDay(900, 1);
            Assert.AreEqual(1250, restored.Cash);
            Assert.AreEqual(4.5f, restored.PreviousAverage);
            Assert.Zero(restored.BeginDay());
            restored.NextDay();
            Assert.AreEqual(2, restored.Day);
            Assert.AreEqual(80, restored.BeginDay());
            Assert.AreEqual(1170, restored.Cash);
        }

        [Test]
        public void InterruptedDay_RestartsFromCashBeforeWages()
        {
            var config = new GameConfig();
            var career = Career.FromSave(new SaveData { Version = 1, Day = 7, Cash = 200,
                Staff = new[] { "Clerk", "Cleaner" } }, config);
            Assert.AreEqual(140, career.BeginDay());
            Assert.Zero(career.BeginDay());
            var save = career.ToSave();
            Assert.AreEqual(200, save.Cash);
            Assert.IsFalse(save.AtDayEnd);
            var restored = Career.FromSave(save, config);
            Assert.IsFalse(restored.WorksToday(StaffRole.Clerk));
            restored.NextDay();
            Assert.AreEqual(7, restored.Day);
            Assert.AreEqual(140, restored.BeginDay());
            Assert.AreEqual(60, restored.Cash);
            Assert.IsTrue(restored.WorksToday(StaffRole.Clerk));
            Assert.IsTrue(restored.WorksToday(StaffRole.Cleaner));
        }

        [Test]
        public void BetweenDays_SavesCurrentCashAndResetsMorningSnapshot()
        {
            var career = Career.FromSave(new SaveData { Version = 1, Cash = 200,
                Staff = new[] { "Clerk", "Cleaner" } }, new GameConfig());
            career.BeginDay();
            career.EndDay(300, 4);
            Assert.AreEqual(360, career.ToSave().Cash);
            career.NextDay();
            Assert.IsFalse(career.ToSave().AtDayEnd);
            Assert.AreEqual(360, career.ToSave().Cash);
            career.BeginDay();
            Assert.AreEqual(360, career.ToSave().Cash);
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        [TestCase(0.99f)]
        [TestCase(5.01f)]
        public void InvalidAverage_UsesConfiguredNeutral(float average)
        {
            var config = new GameConfig { NeutralStars = 3.5f };
            var career = Career.FromSave(new SaveData { PreviousAverage = average }, config);
            Assert.AreEqual(config.NeutralStars, career.PreviousAverage);
        }

        [TestCase(1f)]
        [TestCase(5f)]
        public void BoundaryAverage_IsKept(float average)
        {
            Assert.AreEqual(average, Career.FromSave(new SaveData { PreviousAverage = average },
                new GameConfig()).PreviousAverage);
        }

        [Test]
        public void MalformedValues_AreCorrectedAndEnumNamesAreStrict()
        {
            var career = Career.FromSave(new SaveData { Day = -3, Cash = -7,
                Upgrades = new[] { "Sign", "Sign", null, "", "Future", "1", "sign", "Sign, FifthRow" },
                Staff = new[] { "Cleaner", "Cleaner", null, "Future", "0", "clerk" } }, new GameConfig());
            Assert.AreEqual(1, career.Day);
            Assert.Zero(career.Cash);
            CollectionAssert.AreEqual(new[] { "Sign" }, career.ToSave().Upgrades);
            CollectionAssert.AreEqual(new[] { "Cleaner" }, career.ToSave().Staff);
        }

        [Test]
        public void NullCollectionsAndNullSave_DoNotBreakLoading()
        {
            var save = new SaveData { Upgrades = null, Staff = null, HintsSeen = null, DayEnd = null };
            Assert.DoesNotThrow(() => Career.FromSave(save, new GameConfig()));
            Assert.DoesNotThrow(() => Career.FromSave(null, new GameConfig()));
            Assert.NotNull(save.HintsSeen);
            Assert.NotNull(save.DayEnd);
            Assert.NotNull(save.DayEnd.CommentKeys);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void InvalidDay_IsCorrectedToFirstMorning(int day)
        {
            var career = Career.FromSave(new SaveData { Day = day }, new GameConfig());
            Assert.AreEqual(1, career.Day);
            Assert.IsFalse(career.ToSave().AtDayEnd);
        }

        [Test]
        public void CallerOwnedHintsAndDayEnd_AreKeptWhenLoadingCareer()
        {
            var save = new SaveData { HintsSeen = new[] { "hint.ticket" },
                DayEnd = new DayEndRecord { Profit = 220, Wages = 140, NightCleaning = 10,
                    CommentKeys = new[] { "comment.None.1" } } };
            Career.FromSave(save, new GameConfig());
            CollectionAssert.AreEqual(new[] { "hint.ticket" }, save.HintsSeen);
            Assert.AreEqual(220, save.DayEnd.Profit);
            Assert.AreEqual(140, save.DayEnd.Wages);
            Assert.AreEqual(10, save.DayEnd.NightCleaning);
            CollectionAssert.AreEqual(new[] { "comment.None.1" }, save.DayEnd.CommentKeys);
        }
    }
}
