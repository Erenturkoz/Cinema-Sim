using System;

namespace Cinema.Core
{
    /// <summary>Presentation brightness only; detection range and cone are independent gameplay rules.</summary>
    public static class FlashlightPresentation
    {
        public static float Intensity(float surfaceDistance, GameConfig config)
        {
            float t = Math.Max(0, Math.Min(1, (surfaceDistance - config.FlashlightNearDistance) /
                (config.FlashlightFullDistance - config.FlashlightNearDistance)));
            t = t * t * (3 - 2 * t);
            return config.FlashlightNearIntensity + (config.FlashlightIntensity - config.FlashlightNearIntensity) * t;
        }
    }
}
