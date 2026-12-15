using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class PatienceTests
    {
        [Test]
        public void Patience_40s_AngryAfter20_ExpiredAt40()
        {
            var patience = new Patience(40);
            patience.Tick(20);
            Assert.IsFalse(patience.IsAngry);
            Assert.IsFalse(patience.IsExpired);
            patience.Tick(.25f);
            Assert.IsTrue(patience.IsAngry);
            patience.Tick(19.75f);
            Assert.IsTrue(patience.IsExpired);
            Assert.AreEqual(40, patience.Elapsed, .0001f);
        }
    }
}
