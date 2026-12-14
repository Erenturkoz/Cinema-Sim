namespace Cinema.Core
{
    public class PopcornFill
    {
        private readonly GameConfig config;
        private double elapsed;
        private bool overflowed;
        public PopcornFill(GameConfig config) { this.config = config; }
        public float Fill => (float)(elapsed / config.PopcornFillSeconds);
        public bool IsFull => elapsed >= config.PopcornFillSeconds;

        public bool Tick(float dt)
        {
            if (dt > 0) elapsed += dt;
            if (overflowed || elapsed <= (double)config.PopcornFillSeconds * config.PopcornOverflowFill) return false;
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
