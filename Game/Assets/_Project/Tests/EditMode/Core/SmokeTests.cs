using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    public class SmokeTests
    {
        [Test]
        public void CoreAssemblyLoads() => Assert.AreEqual("Cinema Simulator", CoreInfo.ProductName);
    }
}
