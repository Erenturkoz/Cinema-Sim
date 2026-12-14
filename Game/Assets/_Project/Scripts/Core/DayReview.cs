using System;
using System.Collections.Generic;
using System.Linq;

namespace Cinema.Core
{
    public class DayReview
    {
        private readonly GameConfig config;
        private readonly Dictionary<int, (int stars, MoodReason reason)> reviews =
            new Dictionary<int, (int stars, MoodReason reason)>();

        public DayReview() : this(new GameConfig()) { }
        public DayReview(GameConfig config) { this.config = config; }
        public int Count => reviews.Count;
        public float Average => Count == 0 ? config.NeutralStars : (float)reviews.Values.Average(r => r.stars);

        public void Add(int customerId, int stars, MoodReason reason)
        {
            if (!reviews.ContainsKey(customerId)) reviews.Add(customerId, (stars, reason));
        }

        public IReadOnlyList<(int stars, MoodReason reason)> PickComments(int count, Random rng)
        {
            var candidates = reviews.Values.ToList();
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }

            var result = new List<(int stars, MoodReason reason)>();
            var seen = new HashSet<MoodReason>();
            foreach (var review in candidates)
            {
                if (result.Count >= count) break;
                if (seen.Add(review.reason)) result.Add(review);
            }
            // Fill remaining slots from the shuffled reviews without selecting an entry twice.
            if (result.Count < count)
            {
                seen.Clear();
                foreach (var review in candidates)
                {
                    if (result.Count >= count) break;
                    if (!seen.Add(review.reason)) result.Add(review);
                }
            }
            return result;
        }
    }
}
