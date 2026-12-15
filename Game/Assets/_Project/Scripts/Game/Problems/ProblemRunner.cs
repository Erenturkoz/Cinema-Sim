using System.Collections.Generic;
using Cinema.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Cinema.Game
{
    public class ProblemRunner : MonoBehaviour
    {
        private sealed class Incident
        {
            public ProblemType Type;
            public Component Source;
            public float Started, ResumeAt;
            public bool Hint;
            public HashSet<Customer> Affected;
            public AudioHub.LoopHandle Sound;
        }

        [SerializeField] private Projector projector;
        [SerializeField] private RepairPanel panel;
        [SerializeField] private Transform hallSound;
        private readonly List<Incident> active = new List<Incident>();
        private readonly List<Incident> silent = new List<Incident>();
        private readonly HashSet<Customer> filmCallers = new HashSet<Customer>();
        private readonly List<Customer> buffer = new List<Customer>();
        private CinemaGame game;
        private ProblemDirector director;
        private bool projectorUsed;
        private SeatMap Seats => game.Spawner.Seats;
        private GameConfig Config => game.Config;
        private float Now => game.Flow.Elapsed;

        public RepairPanel Panel => panel;
        public int ActiveCount => active.Count;
        public int Revision { get; private set; }
        public ProblemType TypeAt(int index) => active[index].Type;
        public bool ShowHintAt(int index) => active[index].Hint;

        private void Start()
        {
            game = CinemaGame.Instance;
            buffer.Capacity = Mathf.Max(buffer.Capacity, game.Balance.Seats);
        }

        internal void BeginFilm()
        {
            filmCallers.Clear();
            projectorUsed = false;
            director = new ProblemDirector(Config, game.Random, game.Balance.ProjectorProblemWeight);
            director.BeginFilm(game.Flow.Day, game.Flow.Session);
            game.Flow.FilmAdvanced += Tick;
        }

        private void OnDestroy()
        {
            if (game != null) game.Flow.FilmAdvanced -= Tick;
        }

        private void Tick(float dt)
        {
            foreach (var incident in active) Affect(incident, dt);
            if (Now < Config.FilmSeconds - Config.FilmEdge) ResumeCalls();
            var next = director.Tick(Now, ActiveCount);
            if (next.HasValue) Start(next.Value);
        }

        private void ResumeCalls()
        {
            for (int i = silent.Count - 1; i >= 0 && ActiveCount < Config.MaxActiveProblems; i--)
            {
                var call = silent[i];
                if (Now < call.ResumeAt) continue;
                silent.RemoveAt(i);
                Activate(call);
            }
        }

        private void CollectAudience()
        {
            Seats.CollectSeated(buffer);
            buffer.RemoveAll(c => c.IsSneaker);
        }

        public void Start(ProblemType type)
        {
            if (game == null || game.Flow.Phase != DayPhase.Film || ActiveCount >= Config.MaxActiveProblems) return;
            Component source;
            switch (type)
            {
                case ProblemType.Projector:
                    if (projectorUsed || projector.IsBroken) return;
                    projectorUsed = true;
                    projector.SetBroken(true);
                    source = projector;
                    break;
                case ProblemType.Spill:
                    var dirt = Spill();
                    if (dirt == null) return;
                    dirt.Cleaned += OnCleaned;
                    source = dirt;
                    break;
                case ProblemType.Phone:
                    CollectAudience();
                    for (int i = buffer.Count - 1; i >= 0; i--)
                        if (filmCallers.Contains(buffer[i])) buffer.RemoveAt(i);
                    if (buffer.Count == 0) return;
                    source = buffer[game.Random.Next(buffer.Count)];
                    filmCallers.Add((Customer)source);
                    break;
                default: return;
            }
            Activate(new Incident { Type = type, Source = source, Affected = new HashSet<Customer>(game.Balance.Seats) });
        }

        private Dirt Spill()
        {
            CollectAudience();
            Vector3? fallback = null;
            var path = new NavMeshPath();
            while (buffer.Count > 0)
            {
                int index = game.Random.Next(buffer.Count);
                var point = buffer[index].Seat.StandPoint.position;
                buffer.RemoveAt(index);
                if (!NavMesh.SamplePosition(point, out var hit, Config.SpillSampleMeters, NavMesh.AllAreas)) continue;
                if (!NavMesh.CalculatePath(game.Spawner.Layout.Entrance.position, hit.position, NavMesh.AllAreas, path)
                    || path.status != NavMeshPathStatus.PathComplete) continue;
                // Keep the patch flush with the floor, below the baked navigation surface.
                var spot = hit.position;
                spot.y = point.y;
                bool occupied = false;
                for (int i = 0; i < Dirt.All.Count; i++)
                    if (Vector3.Distance(Dirt.All[i].transform.position, spot) <= Config.SpillSampleMeters)
                    {
                        occupied = true;
                        break;
                    }
                if (!occupied) return Dirt.Spawn(spot, false);
                fallback ??= spot;
            }
            return fallback.HasValue ? Dirt.Spawn(fallback.Value) : null;
        }

        private void Activate(Incident incident)
        {
            incident.Started = Now;
            incident.Hint = game.MarkHintSeen(incident.Type == ProblemType.Projector ? "hint.projector"
                : incident.Type == ProblemType.Spill ? "hint.spill" : "hint.phone");
            if (incident.Type == ProblemType.Phone) incident.Source.GetComponent<PhoneTalk>().SetTalking(true);
            active.Add(incident);
            var at = incident.Type == ProblemType.Projector ? hallSound : incident.Source.transform;
            incident.Sound = AudioHub.Instance?.Loop(incident.Type == ProblemType.Projector ? Sfx.Boo :
                incident.Type == ProblemType.Phone ? Sfx.PhoneChatter : Sfx.Grumble, at);
            Revision++;
            Affect(incident, 0);
        }

        private void Affect(Incident incident, float dt)
        {
            MoodReason reason;
            if (incident.Type == ProblemType.Projector)
            {
                CollectAudience();
                reason = MoodReason.ProjectorBroken;
            }
            else
            {
                Seats.CollectNear(incident.Source.transform.position, Config.NearMeters, buffer);
                reason = incident.Type == ProblemType.Phone ? MoodReason.PhoneNearby : MoodReason.SpillNearby;
            }
            foreach (var customer in buffer)
            {
                if (customer.IsSneaker || customer == incident.Source) continue;
                incident.Affected.Add(customer);
                customer.Mood.Suffer(reason, dt);
            }
        }

        private Incident FindCall(Customer customer)
        {
            foreach (var call in active) if (call.Source == customer) return call;
            foreach (var call in silent) if (call.Source == customer) return call;
            return null;
        }

        internal void Warn(Customer customer)
        {
            var call = FindCall(customer);
            if (call == null || silent.Contains(call))
            {
                game.ShowMessage(filmCallers.Contains(customer) ? "msg.phone_already_quiet" : "msg.warned_innocent");
                return;
            }
            if (director.WarnSucceeds()) Finish(call, true);
            else
            {
                Deactivate(call);
                call.ResumeAt = Now + director.PhoneResumeDelay();
                silent.Add(call);
            }
        }

        internal void Eject(Customer customer)
        {
            var call = FindCall(customer);
            if (filmCallers.Contains(customer))
            {
                customer.Mood.ForceOneStar(MoodReason.EjectedPhone);
                if (call != null) Finish(call, true);
                return;
            }
            customer.Mood.ForceOneStar(MoodReason.EjectedUnfairly);
            game.Ledger.RefundTicket();
            Seats.CollectNear(customer.transform.position, Config.NearMeters, buffer);
            foreach (var other in buffer)
                if (!other.IsSneaker && other != customer) other.Mood.Apply(MoodReason.NeighbourEjected);
        }

        internal void Departing(Customer customer)
        {
            foreach (var incident in active) incident.Affected.Remove(customer);
            foreach (var incident in silent) incident.Affected.Remove(customer);
            var call = FindCall(customer);
            if (call != null) Finish(call, false);
            CollectAudience();
            if (buffer.Count > 1) return;
            for (int i = active.Count - 1; i >= 0; i--)
                if (active[i].Type == ProblemType.Spill) Finish(active[i], false);
        }

        private void OnCleaned(Dirt dirt) => Solve(ProblemType.Spill, dirt);

        public void Solve(ProblemType type, object source)
        {
            if (source is PhoneTalk phone) source = phone.GetComponent<Customer>();
            if (type == ProblemType.Projector && ReferenceEquals(source, projector))
            {
                projector.SetBroken(false);
                panel.ResetRepair();
            }
            foreach (var incident in active)
            {
                if (incident.Type != type || !ReferenceEquals(incident.Source, source)) continue;
                Finish(incident, true);
                return;
            }
        }

        private void Deactivate(Incident incident)
        {
            if (!active.Remove(incident)) return;
            incident.Sound?.Stop();
            incident.Sound = null;
            if (incident.Source is Dirt dirt) dirt.Cleaned -= OnCleaned;
            if (incident.Source is Customer caller) caller.GetComponent<PhoneTalk>().SetTalking(false);
            Revision++;
        }

        private void Finish(Incident incident, bool solved)
        {
            Deactivate(incident);
            silent.Remove(incident);
            if (!solved || Now - incident.Started > Config.FastFixSeconds) return;
            foreach (var customer in incident.Affected)
                if (customer != null) customer.Mood.Apply(MoodReason.FastFix);
        }

        public void EndAll()
        {
            if (game == null) return;
            game.Flow.FilmAdvanced -= Tick;
            while (active.Count > 0) Deactivate(active[active.Count - 1]);
            silent.Clear();
            buffer.Clear();
            projector.Repair();
        }
    }
}
