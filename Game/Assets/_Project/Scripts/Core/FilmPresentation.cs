namespace Cinema.Core
{
    public static class FilmPresentation
    {
        public static float AudioLevel(float distance, bool differentRoom, GameConfig config)
        {
            float linear = 1 - System.Math.Max(0, System.Math.Min(1,
                (distance - config.AudioMinDistance) / (config.AudioMaxDistance - config.AudioMinDistance)));
            return linear * (differentRoom ? config.AudioOtherRoomLevel : 1);
        }

        public static bool ShouldApplaud(float totalMood, int seatedCount, GameConfig config)
            => seatedCount > 0 && totalMood / seatedCount >= config.ApplauseMoodThreshold;
    }
}
