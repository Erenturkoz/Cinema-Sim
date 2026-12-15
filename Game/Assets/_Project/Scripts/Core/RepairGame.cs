namespace Cinema.Core
{
    public class RepairGame
    {
        private readonly GameConfig config;
        private double cycle;
        public RepairGame(GameConfig config) { this.config = config; }
        public float Needle => (float)(cycle <= 1 ? cycle : 2 - cycle);
        public int Hits { get; private set; }
        public bool IsDone => Hits >= config.RepairRequiredHits;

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
