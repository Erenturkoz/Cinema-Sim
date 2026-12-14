using System;

namespace Cinema.Core
{
    public static class Demand
    {
        public static int CustomersFor(int baseCount, float averageStars, GameConfig config)
        {
            float demand = baseCount * (1 + (averageStars - config.NeutralStars) * config.DemandPerStar);
            return Math.Max(1, Math.Min(config.Seats, (int)Math.Round(demand, MidpointRounding.AwayFromZero)));
        }
    }
}
