using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode.Core
{
    public class FlashlightPresentationTests
    {
        [Test]
        public void NearbySurface_IsSoft_FarHallKeepsFullIntensity_AndRulesStayUnchanged()
        {
            var config = new GameConfig();
            Assert.LessOrEqual(FlashlightPresentation.Intensity(1.3f, config), 3);
            Assert.AreEqual(config.FlashlightIntensity, FlashlightPresentation.Intensity(8, config));
            Assert.AreEqual(config.FlashlightIntensity, FlashlightPresentation.Intensity(float.PositiveInfinity, config));
            Assert.Greater(FlashlightPresentation.Intensity(2.5f, config), FlashlightPresentation.Intensity(1.3f, config));
            Assert.Less(FlashlightPresentation.Intensity(2.5f, config), config.FlashlightIntensity);
            Assert.AreEqual(8, config.FlashlightMeters);
            Assert.AreEqual(15, config.FlashlightHalfAngle);
        }
    }
}
