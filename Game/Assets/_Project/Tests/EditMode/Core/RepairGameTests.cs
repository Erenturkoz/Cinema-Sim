using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class RepairGameTests
    {
        [Test]
        public void Repair_ThreeGreenPresses_IsDone()
        {
            var repair = new RepairGame(new GameConfig());
            repair.Tick(.5f / 1.2f);
            Assert.AreEqual(.5f, repair.Needle, .00001f);
            for (int i = 0; i < 3; i++) Assert.IsTrue(repair.Press());
            Assert.AreEqual(3, repair.Hits);
            Assert.IsTrue(repair.IsDone);
            Assert.IsFalse(repair.Press());
            Assert.AreEqual(3, repair.Hits);
        }

        [Test]
        public void Repair_MissKeepsHits()
        {
            var repair = new RepairGame(new GameConfig());
            Assert.AreEqual(0, repair.Needle);
            Assert.IsFalse(repair.Press());
            repair.Tick(.5f / 1.2f);
            Assert.IsTrue(repair.Press());
            repair.Tick(.5f / 1.2f);
            Assert.IsFalse(repair.Press());
            Assert.AreEqual(1, repair.Hits);
        }

        [Test]
        public void Repair_NeedleBouncesAndLargeDtDoesNotDrift()
        {
            var repair = new RepairGame(new GameConfig { RepairNeedleSpeed = 1.25f });
            repair.Tick(1000000);
            Assert.AreEqual(0, repair.Needle);
            repair.Tick(.8f);
            Assert.AreEqual(1, repair.Needle, .00001f);
            repair.Tick(.4f);
            Assert.AreEqual(.5f, repair.Needle, .00001f);
            repair.Tick(.4f);
            Assert.AreEqual(0, repair.Needle, .00001f);
        }

        [Test]
        public void Repair_DefaultSpeed_LargeDtReturnsToCycleOrigin()
        {
            var repair = new RepairGame(new GameConfig());
            repair.Tick(1000000);
            Assert.AreEqual(0, repair.Needle, .00001f);
            repair.Tick(.25f);
            Assert.AreEqual(.3f, repair.Needle, .00001f);
        }

        [Test]
        public void Repair_UsesConfiguredZoneAndRequiredHits()
        {
            var repair = new RepairGame(new GameConfig
            {
                RepairNeedleSpeed = 1, RepairGreenMin = .25f, RepairGreenMax = .75f, RepairRequiredHits = 2
            });
            repair.Tick(.25f);
            Assert.IsTrue(repair.Press());
            repair.Tick(.5f);
            Assert.IsTrue(repair.Press());
            Assert.IsTrue(repair.IsDone);
        }
    }
}
