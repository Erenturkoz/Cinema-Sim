namespace Cinema.Core
{
    public static class FilmPresentation
    {
        public static bool ShouldApplaud(float totalMood, int seatedCount, GameConfig config)
            => seatedCount > 0 && totalMood / seatedCount >= config.ApplauseMoodThreshold;
    }
}
