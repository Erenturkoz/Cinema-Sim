namespace Cinema.Core
{
    public class Patience
    {
        private readonly float limit;
        private double elapsed;
        public Patience(float limit) { this.limit = limit; }
        public float Elapsed => (float)elapsed;
        public bool IsAngry => elapsed > limit / 2;
        public bool IsExpired => elapsed >= limit;
        public void Tick(float dt) { if (dt > 0) elapsed += dt; }
    }
}
