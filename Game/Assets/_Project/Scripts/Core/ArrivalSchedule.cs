using System;

namespace Cinema.Core
{
    /// <summary>Seeded arrival times. An impossible test/custom window expands to the minimum safe duration.</summary>
    public static class ArrivalSchedule
    {
        public static float[] Create(int count, bool singlesOnly, Random random, GameConfig config)
        {
            if (count <= 0) return Array.Empty<float>();
            var times = new float[count];
            if (count == 1) return times;
            var quiet = new bool[count - 1];
            var gaps = new double[count - 1];
            int index = 0;
            while (index < count)
            {
                int group = singlesOnly || random.NextDouble() < config.ArrivalSingleChance ? 1 :
                    random.Next(config.ArrivalGroupMin, config.ArrivalGroupMax + 1);
                group = Math.Min(group, count - index);
                for (int j = 0; j < group && index < count - 1; j++, index++)
                    quiet[index] = j == group - 1;
                if (index == count - 1) break;
            }
            double minimum = config.ArrivalMinimumSeconds;
            double window = Math.Max(config.SpawnWindowSeconds - config.ArrivalWindowSlackSeconds, minimum * (count - 1));
            double available = window - minimum * (count - 1);
            double wanted = 0;
            for (int i = 0; i < gaps.Length; i++)
            {
                gaps[i] = quiet[i] ? config.ArrivalQuietMinSeconds - minimum + random.NextDouble() :
                    random.NextDouble() * (config.ArrivalGroupMaxSeconds - minimum);
                wanted += gaps[i];
            }
            // Keep close group members close; spend spare time on quiet gaps.
            double scale = wanted > available ? available / wanted : 1;
            double extra = Math.Max(0, available - wanted);
            double weight = 0;
            for (int i = 0; i < gaps.Length; i++) if (quiet[i]) weight += gaps[i];
            double elapsed = 0;
            for (int i = 0; i < gaps.Length; i++)
            {
                elapsed += minimum + gaps[i] * scale + (quiet[i] && weight > 0 ? extra * gaps[i] / weight : 0);
                times[i + 1] = (float)elapsed;
            }
            return times;
        }
    }
}
