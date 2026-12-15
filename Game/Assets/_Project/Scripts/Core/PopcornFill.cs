namespace Cinema.Core
{
    public class PopcornFill
    {
        private readonly GameConfig config;
        private double elapsed;
        private bool overflowed;
        private readonly float fillSeconds;
        public PopcornFill(GameConfig config, float? fillSeconds = null)
        { this.config = config; this.fillSeconds = fillSeconds ?? config.PopcornFillSeconds; }
        public float Fill => (float)(elapsed / fillSeconds);
        public bool IsFull => elapsed >= fillSeconds;

        public bool Tick(float dt)
        {
            if (dt > 0) elapsed += dt;
            if (overflowed || elapsed <= (double)fillSeconds * config.PopcornOverflowFill) return false;
            overflowed = true;
            return true;
        }

        public void Reset()
        {
            elapsed = 0;
            overflowed = false;
        }
    }
}
