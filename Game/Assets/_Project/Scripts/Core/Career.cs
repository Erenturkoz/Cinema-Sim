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
        private int morningCash;

        public Career(GameConfig config)
        {
            this.config = config;
            PreviousAverage = config.NeutralStars;
        }

        public int Day { get; private set; } = 1;
        public int Cash { get; private set; }
        public float PreviousAverage { get; private set; }
        public event Action Changed;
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
            Changed?.Invoke();
            return true;
        }

        public void SetHired(StaffRole role, bool value)
        {
            bool changed = value ? hired.Add(role) : hired.Remove(role);
            if (changed) Changed?.Invoke();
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
            morningCash = Cash;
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

        public SaveData ToSave()
        {
            return new SaveData
            {
                Version = SaveData.CurrentVersion,
                Day = Day,
                Cash = begun && !ended ? morningCash : Cash,
                PreviousAverage = PreviousAverage,
                Upgrades = Names(owned),
                Staff = Names(hired),
                AtDayEnd = ended
            };
        }

        public static Career FromSave(SaveData save, GameConfig config)
        {
            var career = new Career(config);
            if (save == null) return career;
            save.EnsureCollections();
            career.Day = Math.Max(1, save.Day);
            career.Cash = Math.Max(0, save.Cash);
            career.PreviousAverage = !float.IsNaN(save.PreviousAverage)
                && save.PreviousAverage >= 1f && save.PreviousAverage <= 5f
                ? save.PreviousAverage : config.NeutralStars;
            ReadNames(save.Upgrades, career.owned);
            ReadNames(save.Staff, career.hired);
            career.ended = save.AtDayEnd;
            if (career.ended) career.active.UnionWith(career.owned);
            return career;
        }

        private static string[] Names<T>(HashSet<T> values) where T : struct, Enum
        {
            var names = new List<string>();
            foreach (T value in Enum.GetValues(typeof(T)))
                if (values.Contains(value)) names.Add(value.ToString());
            return names.ToArray();
        }

        private static void ReadNames<T>(string[] names, HashSet<T> values) where T : struct, Enum
        {
            foreach (string name in names)
                if (name != null && Enum.TryParse(name, out T value)
                    && Enum.IsDefined(typeof(T), value) && value.ToString() == name)
                    values.Add(value);
        }
    }
}
