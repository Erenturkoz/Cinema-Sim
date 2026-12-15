using System;
using System.Collections.Generic;

namespace Cinema.Core
{
    public class Career
    {
        private readonly GameConfig config;
        private readonly HashSet<Upgrade> owned = new HashSet<Upgrade>();
        private readonly HashSet<Upgrade> active = new HashSet<Upgrade>();
        private readonly HashSet<StaffRole> hired = new HashSet<StaffRole>();
        private readonly HashSet<StaffRole> working = new HashSet<StaffRole>();
        private bool begun;
        private bool ended;

        public Career(GameConfig config)
        {
            this.config = config;
            PreviousAverage = config.NeutralStars;
        }

        public int Day { get; private set; } = 1;
        public int Cash { get; private set; }
        public float PreviousAverage { get; private set; }
        public bool Owns(Upgrade upgrade) => owned.Contains(upgrade);
        internal bool IsActive(Upgrade upgrade) => active.Contains(upgrade);
        public bool IsHired(StaffRole role) => hired.Contains(role);
        public bool WorksToday(StaffRole role) => working.Contains(role);

        public int PriceOf(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.FastPopcorn: return config.FastPopcornPrice;
                case Upgrade.Sign: return config.SignPrice;
                case Upgrade.SturdyProjector: return config.SturdyProjectorPrice;
                case Upgrade.ComfySeats: return config.ComfySeatsPrice;
                case Upgrade.FifthRow: return config.FifthRowPrice;
                default: throw new ArgumentOutOfRangeException(nameof(upgrade));
            }
        }

        public int MissingFor(Upgrade upgrade) => Math.Max(0, PriceOf(upgrade) - Cash);

        public bool TryBuy(Upgrade upgrade)
        {
            if (Owns(upgrade) || MissingFor(upgrade) > 0) return false;
            Cash -= PriceOf(upgrade);
            owned.Add(upgrade);
            return true;
        }

        public void SetHired(StaffRole role, bool value)
        {
            if (value) hired.Add(role);
            else hired.Remove(role);
        }

        public int WageOf(StaffRole role)
        {
            switch (role)
            {
                case StaffRole.Clerk: return config.ClerkWage;
                case StaffRole.Cleaner: return config.CleanerWage;
                default: throw new ArgumentOutOfRangeException(nameof(role));
            }
        }

        // Returns only this call's payment, so a duplicate call cannot charge a ledger twice.
        public int BeginDay()
        {
            if (begun || ended) return 0;
            begun = true;
            active.Clear();
            active.UnionWith(owned);
            working.Clear();
            return Pay(StaffRole.Clerk) + Pay(StaffRole.Cleaner);
        }

        private int Pay(StaffRole role)
        {
            int wage = WageOf(role);
            if (!IsHired(role) || Cash < wage) return 0;
            Cash -= wage;
            working.Add(role);
            return wage;
        }

        // Pass ledger.Profit + ledger.Wages: wages have already left Cash in BeginDay.
        public void EndDay(int profitWithoutWages, float average)
        {
            if (ended) return;
            ended = true;
            Cash = Math.Max(0, Cash + profitWithoutWages);
            PreviousAverage = average;
        }

        public void NextDay()
        {
            if (!ended) return;
            Day++;
            begun = false;
            ended = false;
        }
    }
}
