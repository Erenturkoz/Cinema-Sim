namespace Cinema.Core
{
    public class Balance
    {
        private readonly GameConfig config;
        private readonly Career career;

        public Balance(GameConfig config, Career career)
        {
            this.config = config;
            this.career = career;
        }

        public float PopcornFillSeconds => career.IsActive(Upgrade.FastPopcorn)
            ? config.FastPopcornFillSeconds : config.PopcornFillSeconds;
        public int Seats => config.Seats + (career.IsActive(Upgrade.FifthRow) ? config.FifthRowSeats : 0);
        public float StartMood => career.IsActive(Upgrade.ComfySeats) ? config.ComfySeatsStartMood : config.StartMood;
        public int RepairRequiredHits => career.IsActive(Upgrade.SturdyProjector)
            ? config.SturdyProjectorRepairRequiredHits : config.RepairRequiredHits;
        public float ProjectorProblemWeight => config.ProjectorProblemWeight * (career.IsActive(Upgrade.SturdyProjector)
            ? config.SturdyProjectorProblemWeightMultiplier : 1f);

        public int BaseCustomers(int session)
        {
            int count = config.BaseCustomers[session];
            if (career.Day == 1 && session == 0) return count;
            if (career.IsActive(Upgrade.Sign)) count += config.SignBaseCustomers;
            if (career.IsActive(Upgrade.FifthRow)) count += config.FifthRowBaseCustomers;
            return count;
        }
    }
}
