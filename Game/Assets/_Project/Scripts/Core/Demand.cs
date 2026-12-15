using System;

namespace Cinema.Core
{
    public static class Demand
    {
        public static int SessionCustomers(int demand, Random random, GameConfig config)
            => SessionCustomers(demand, random, config.Seats, config);

        public static int SessionCustomers(int demand, Random random, int seats, GameConfig config)
        {
            int low = Math.Max(1, (int)Math.Ceiling(demand * (1d - config.CustomerCountVariation) - .00001));
            int high = Math.Max(low, (int)Math.Floor(demand * (1d + config.CustomerCountVariation) + .00001));
            return Math.Min(seats, random.Next(low, high + 1));
        }

        public static bool AllowSneaker(int day, int session, int free, int expected, Func<double> roll, GameConfig config)
            => (day != 1 || session != 0) && free > expected && roll() < config.SneakerChance;

        public static int CustomersFor(int baseCount, float averageStars, GameConfig config)
            => CustomersFor(baseCount, averageStars, config.Seats, config);

        public static int CustomersFor(int baseCount, float averageStars, int seats, GameConfig config)
        {
            float demand = baseCount * (1 + (averageStars - config.NeutralStars) * config.DemandPerStar);
            return Math.Max(1, Math.Min(seats, (int)Math.Round(demand, MidpointRounding.AwayFromZero)));
        }
    }
}
