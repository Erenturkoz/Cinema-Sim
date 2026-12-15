using System;

namespace Cinema.Core
{
    public enum DayPhase { BoxOffice, Film, Cleanup, Summary }

    public class DayFlow
    {
        private readonly GameConfig config;
        private double elapsed;
        private int lateTicks;

        public DayFlow(GameConfig config, int startDay = 1, bool atSummary = false)
        {
            this.config = config;
            Day = startDay;
            if (atSummary)
            {
                Session = config.BaseCustomers.Length - 1;
                Phase = DayPhase.Summary;
            }
        }

        public int Day { get; private set; } = 1;
        public int Session { get; private set; }
        public DayPhase Phase { get; private set; } = DayPhase.BoxOffice;
        public float Elapsed => (float)elapsed;
        public event Action<DayPhase> PhaseChanged;
        public event Action FilmLateTick;
        public event Action<float> FilmAdvanced;

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            double remaining = dt;
            while (true)
            {
                if (Phase == DayPhase.BoxOffice)
                {
                    elapsed += remaining;
                    int due = (int)Math.Max(0, Math.Floor((elapsed - config.BoxOfficeSeconds) / config.FilmLateStep));
                    while (lateTicks < due)
                    {
                        lateTicks++;
                        FilmLateTick?.Invoke();
                    }
                    return;
                }
                if (Phase == DayPhase.Summary)
                {
                    elapsed += remaining;
                    return;
                }

                double duration = Phase == DayPhase.Film ? config.FilmSeconds : config.CleanupSeconds;
                double step = Math.Min(remaining, duration - elapsed);
                elapsed += step;
                remaining -= step;
                if (Phase == DayPhase.Film && step > 0) FilmAdvanced?.Invoke((float)step);
                if (elapsed < duration) return;

                if (Phase == DayPhase.Film) ChangePhase(DayPhase.Cleanup);
                else if (Session + 1 < config.BaseCustomers.Length)
                {
                    Session++;
                    ChangePhase(DayPhase.BoxOffice);
                }
                else ChangePhase(DayPhase.Summary);
                if (remaining <= 0) return;
            }
        }

        public bool TryStartFilm()
        {
            if (Phase != DayPhase.BoxOffice) return false;
            ChangePhase(DayPhase.Film);
            return true;
        }

        public void StartNextDay()
        {
            if (Phase != DayPhase.Summary) return;
            Day++;
            Session = 0;
            ChangePhase(DayPhase.BoxOffice);
        }

        private void ChangePhase(DayPhase phase)
        {
            Phase = phase;
            elapsed = 0;
            lateTicks = 0;
            PhaseChanged?.Invoke(phase);
        }
    }
}
