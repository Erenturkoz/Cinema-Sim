using System;
using System.Collections.Generic;

namespace Cinema.Core
{
    public enum MoodReason
    {
        None, FastTicket, GotPopcorn, NoPopcorn, DirtyHall, FilmLate, ProjectorBroken,
        SpillNearby, PhoneNearby, FastFix, NeighbourEjected, QueueTooLong, EjectedUnfairly, EjectedPhone, WrongSeat
    }

    public class CustomerMood
    {
        private readonly GameConfig config;
        private readonly Dictionary<MoodReason, float> impacts = new Dictionary<MoodReason, float>();
        private bool forcedOneStar;
        private MoodReason forcedReason;

        public CustomerMood(GameConfig config, float? startMood = null)
        {
            this.config = config;
            Value = Math.Max(config.MoodMinimum, Math.Min(config.MoodMaximum, startMood ?? config.StartMood));
        }

        public float Value { get; private set; }
        public int Stars
        {
            get
            {
                if (forcedOneStar) return config.MinimumStars;
                int stars = config.MinimumStars;
                foreach (float threshold in config.StarThresholds)
                    if (Value >= threshold) stars++;
                return Math.Min(config.MaximumStars, stars);
            }
        }

        public MoodReason StrongestReason
        {
            get
            {
                if (forcedOneStar) return forcedReason;
                var strongest = MoodReason.None;
                float largest = 0;
                foreach (var impact in impacts)
                    if (Math.Abs(impact.Value) > largest)
                    {
                        largest = Math.Abs(impact.Value);
                        strongest = impact.Key;
                    }
                return strongest;
            }
        }

        public void Apply(MoodReason reason)
        {
            float effect = reason switch
            {
                MoodReason.FastTicket => config.FastTicketBonus,
                MoodReason.GotPopcorn => config.GotPopcornBonus,
                MoodReason.WrongSeat => -config.WrongSeatPenalty,
                MoodReason.NoPopcorn => -config.NoPopcornPenalty,
                MoodReason.DirtyHall => -config.DirtyHallPenalty,
                MoodReason.FilmLate => -config.FilmLatePenalty,
                MoodReason.FastFix => config.FastFixBonus,
                MoodReason.NeighbourEjected => -config.NeighbourEjectedPenalty,
                _ => 0
            };
            Change(reason, effect);
        }

        public void Suffer(MoodReason problem, float dt)
        {
            if (dt > 0) Change(problem, -config.SufferPerSecond * dt);
        }

        public void ForceOneStar(MoodReason reason)
        {
            forcedOneStar = true;
            forcedReason = reason;
        }

        private void Change(MoodReason reason, float delta)
        {
            float previous = Value;
            Value = Math.Max(config.MoodMinimum, Math.Min(config.MoodMaximum, Value + delta));
            impacts.TryGetValue(reason, out float total);
            impacts[reason] = total + Value - previous;
        }
    }
}
