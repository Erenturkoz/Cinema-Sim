using System;

namespace Cinema.Core
{
    /// <summary>Chooses which loc key holds a customer's day-end comment. Stars matter only for MoodReason.None.</summary>
    public static class CommentKeys
    {
        public const int Variants = 2;
        public const int HappyVariants = 3;

        public static string Pick(MoodReason reason, int stars, Random rng, GameConfig config)
        {
            if (reason == MoodReason.None && stars == config.MaximumStars)
                return string.Format("comment.Happy.{0}", rng.Next(HappyVariants) + 1);
            return string.Format("comment.{0}.{1}", reason, rng.Next(Variants) + 1);
        }
    }
}
