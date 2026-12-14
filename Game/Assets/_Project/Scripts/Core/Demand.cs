using System;

namespace Cinema.Core
{
    public static class Demand
    {
        public static bool AllowSneaker(int day, int session, int free, int expected, Func<double> roll, GameConfig config)
            => (day != 1 || session != 0) && free > expected && roll() < config.SneakerChance;

        public static int CustomersFor(int baseCount, float averageStars, GameConfig config)
        {
            float demand = baseCount * (1 + (averageStars - config.NeutralStars) * config.DemandPerStar);
            return Math.Max(1, Math.Min(config.Seats, (int)Math.Round(demand, MidpointRounding.AwayFromZero)));
        }
    }
}
