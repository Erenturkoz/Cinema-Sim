namespace Cinema.Core
{
    public class RepairGame
    {
        private readonly GameConfig config;
        private double cycle;
        public int RequiredHits { get; }
        public RepairGame(GameConfig config, int? requiredHits = null)
        { this.config = config; RequiredHits = requiredHits ?? config.RepairRequiredHits; }
        public float Needle => (float)(cycle <= 1 ? cycle : 2 - cycle);
        public int Hits { get; private set; }
        public bool IsDone => Hits >= RequiredHits;

        public void Tick(float dt)
        {
            if (dt > 0) cycle = (cycle + (double)dt * config.RepairNeedleSpeed) % 2;
        }

        public bool Press()
        {
            if (IsDone || Needle < config.RepairGreenMin || Needle > config.RepairGreenMax) return false;
            Hits++;
            return true;
        }
    }
}
