using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    /// <summary>Scene reactions to the session clock; the clock and books remain in CinemaGame.</summary>
    public class FilmSession : MonoBehaviour
    {
        [SerializeField] private HallDoor door;
        [SerializeField] private LightSwitch lights;
        [SerializeField] private FilmScreen screen;
        [SerializeField] private PopcornMachine machine;
        [SerializeField] private GameObject dirtPrefab;
        [SerializeField] private Bounds hallBounds;
        private CinemaGame game;
        public static FilmSession Instance { get; private set; }
        public ProblemRunner Problems { get; private set; }
        public GameObject DirtPrefab => dirtPrefab;
        public Bounds HallBounds => hallBounds;
        public HallDoor Door => door;
        public PopcornMachine Machine => machine;
        public LightSwitch Lights => lights;

        private void Awake()
        {
            Instance = this;
            Problems = GetComponent<ProblemRunner>();
            game = CinemaGame.Instance;
            game.Flow.PhaseChanged += PhaseChanged;
            game.Flow.FilmLateTick += LateTick;
        }
        private void OnDestroy()
        {
            if (game != null)
            {
                game.Flow.PhaseChanged -= PhaseChanged;
                game.Flow.FilmLateTick -= LateTick;
            }
            if (Instance == this) Instance = null;
        }
        private void LateTick()
        {
            foreach (var customer in game.Spawner.Seats.Seated)
                if (!customer.IsSneaker) customer.Mood.Apply(MoodReason.FilmLate);
        }
        private void PhaseChanged(DayPhase phase)
        {
            if (phase == DayPhase.BoxOffice)
            {
                door.Close();
                foreach (var tool in HeldTool.All.ToArray())
                    if (!tool.IsHeld && tool.GetComponent<Bucket>() != null) tool.GetComponent<Bucket>().Consume();
            }
            else if (phase == DayPhase.Film)
            {
                lights.SetOn(false);
                screen.Show(true);
                Problems.BeginFilm();
                game.Spawner.Desk.DiscardPrinted();
                // Removing a customer promotes overflow: every original entrant must resolve once.
                foreach (var customer in Snapshot())
                {
                    if (customer.State == CustomerState.Entering || customer.State == CustomerState.TicketQueue)
                    {
                        customer.Mood.ForceOneStar(MoodReason.QueueTooLong);
                        customer.Leave(true);
                    }
                    else if (customer.State == CustomerState.PopcornQueue)
                    {
                        customer.SkipPopcorn();
                        customer.EnterHall();
                    }
                    else if (customer.State == CustomerState.WaitingDoor) customer.EnterHall();
                }
            }
            else if (phase == DayPhase.Cleanup)
            {
                float total = 0;
                int seated = 0;
                foreach (var customer in game.Spawner.Seats.Seated)
                {
                    if (customer.IsSneaker) continue;
                    total += customer.Mood.Value;
                    seated++;
                }
                if (FilmPresentation.ShouldApplaud(total, seated, game.Config))
                    AudioHub.Instance?.Play(Sfx.Applause, hallBounds.center);
                Problems.EndAll();
                screen.Show(false);
                int popcorn = 0;
                foreach (var customer in Snapshot())
                {
                    if (customer.Seat == null) continue;
                    if (customer.IsSneaker && customer.State == CustomerState.Seated) game.Ledger.RecordSneaker();
                    if (customer.State == CustomerState.Seated && customer.HasPopcorn && ++popcorn % game.Config.PopcornDirtEvery == 0)
                        Dirt.Spawn(customer.Seat.StandPoint.position);
                    customer.Leave(true);
                }
            }
        }
        private Customer[] Snapshot()
        {
            var result = new Customer[game.Spawner.Customers.Count];
            for (int i = 0; i < result.Length; i++) result[i] = game.Spawner.Customers[i];
            return result;
        }
    }
}
