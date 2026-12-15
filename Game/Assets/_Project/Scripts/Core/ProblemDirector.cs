using System;
using System.Collections.Generic;

namespace Cinema.Core
{
    public enum ProblemType { Projector, Spill, Phone }

    public class ProblemDirector
    {
        private readonly GameConfig config;
        private readonly Random rng;
        private readonly float projectorWeight;
        private readonly List<(double time, ProblemType type)> planned = new List<(double time, ProblemType type)>();
        private int next;
        private double lastStart;

        public ProblemDirector(GameConfig config, Random rng, float? projectorWeight = null)
        {
            this.config = config;
            this.rng = rng;
            this.projectorWeight = projectorWeight ?? config.ProjectorProblemWeight;
        }

        public void BeginFilm(int day, int session)
        {
            planned.Clear();
            next = 0;
            lastStart = double.NegativeInfinity;
            bool tutorial = day == 1 && session == 0;
            int count = tutorial ? 2 : config.ProblemsPerFilm[session];
            if (count <= 0) return;
            double available = config.FilmSeconds - 2 * config.FilmEdge;
            // Invalidly short custom films cannot fit the requested number of starts.
            if (available < 0) return;
            if (config.ProblemGap > 0)
                count = Math.Min(count, (int)Math.Floor(available / config.ProblemGap) + 1);
            double slack = available - (count - 1) * config.ProblemGap;
            var offsets = new double[count];
            for (int i = 0; i < count; i++) offsets[i] = rng.NextDouble() * slack;
            Array.Sort(offsets);
            bool projectorUsed = false;
            bool phoneFirst = rng.Next(2) == 0;
            for (int i = 0; i < count; i++)
            {
                ProblemType type;
                if (tutorial) type = (i == 0) == phoneFirst ? ProblemType.Phone : ProblemType.Spill;
                else
                {
                    // Preserve the original seeded sequence at the default weight.
                    if (projectorWeight == 1f) type = (ProblemType)rng.Next(3);
                    else
                    {
                        double roll = rng.NextDouble() * (Math.Max(0, projectorWeight) + 2);
                        type = roll < projectorWeight ? ProblemType.Projector
                            : roll < projectorWeight + 1 ? ProblemType.Spill : ProblemType.Phone;
                    }
                    if (type == ProblemType.Projector && projectorUsed)
                        type = rng.Next(2) == 0 ? ProblemType.Spill : ProblemType.Phone;
                }
                if (type == ProblemType.Projector) projectorUsed = true;
                planned.Add((config.FilmEdge + i * config.ProblemGap + offsets[i], type));
            }
        }

        public ProblemType? Tick(float filmTime, int activeCount)
        {
            if (filmTime > config.FilmSeconds - config.FilmEdge)
            {
                next = planned.Count;
                return null;
            }
            if (filmTime < config.FilmEdge || activeCount >= config.MaxActiveProblems || next >= planned.Count)
                return null;
            if (filmTime < planned[next].time || filmTime - lastStart < config.ProblemGap) return null;
            lastStart = filmTime;
            return planned[next++].type;
        }

        public bool WarnSucceeds() => rng.NextDouble() < config.WarnSuccessProbability;
        public float PhoneResumeDelay() => (float)(config.PhoneResumeMinSeconds +
            rng.NextDouble() * (config.PhoneResumeMaxSeconds - config.PhoneResumeMinSeconds));
    }
}
