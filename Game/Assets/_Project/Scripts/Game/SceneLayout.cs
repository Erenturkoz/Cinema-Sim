using System;
using System.Linq;
using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    /// <summary>Named markers of the cinema so other scripts never need Find calls.</summary>
    [DefaultExecutionOrder(-90)]
    public class SceneLayout : MonoBehaviour
    {
        public Transform Entrance;
        public Transform Exit;
        public Transform Foyer;
        public Transform BoxOfficeStand;
        public Transform PopcornStand;
        public Transform[] TicketQueue;
        public Transform[] PopcornQueue;
        public Transform[] FoyerSpots;
        public Transform HallDoorWait;
        [SerializeField] private Seat[] baseSeats = Array.Empty<Seat>();
        public Seat[] FifthRowSeats;
        public GameObject CustomerPrefab;
        public Clerk ClerkPrefab;
        public Cleaner CleanerPrefab;
        public Transform ClerkStand, CleanerStand;
        private Clerk clerk;
        private Cleaner cleaner;
        public UpgradeVisual[] Upgrades;
        public NavMeshSwitch Navigation;
        private CinemaGame game;
        private Seat[] activeSeats;
        private bool fifthRowActive;
        public Seat[] ActiveSeats => activeSeats ?? baseSeats;
        public event Action SeatsChanged;

        private void Awake()
        {
            game = CinemaGame.Instance;
            game.DayStarted += StartShift;
            ApplyUpgrades(); // The menu and a resumed summary both precede the first morning.
        }

        private void OnDestroy()
        {
            if (game != null) game.DayStarted -= StartShift;
        }

        private void StartShift()
        {
            // Remove yesterday's agent before the surface changes.
            EndShift(clerk);
            EndShift(cleaner);
            ApplyUpgrades();
            clerk = game.Career.WorksToday(StaffRole.Clerk)
                ? Instantiate(ClerkPrefab, ClerkStand.position, ClerkStand.rotation) : null;
            cleaner = game.Career.WorksToday(StaffRole.Cleaner)
                ? Instantiate(CleanerPrefab, CleanerStand.position, CleanerStand.rotation) : null;
        }

        private static void EndShift(StaffMember member)
        {
            if (member == null) return;
            member.gameObject.SetActive(false);
            Destroy(member.gameObject);
        }

        private void ApplyUpgrades()
        {
            foreach (var visual in Upgrades) visual.Apply(game.Career.IsActive(visual.upgrade));
            bool expanded = game.Career.IsActive(Upgrade.FifthRow);
            if (activeSeats != null && expanded == fifthRowActive) return;
            fifthRowActive = expanded;

            Navigation.Apply(expanded);
            activeSeats = expanded ? FifthRowSeats.Concat(baseSeats).ToArray() : baseSeats;
            // Both arrays are built front to back. Derive letters anew from physical rows.
            int row = 0;
            for (int i = 0; i < activeSeats.Length; i++)
            {
                if (i > 0 && activeSeats[i].transform.position.z != activeSeats[i - 1].transform.position.z) row++;
                activeSeats[i].Row = row;
            }
            GetComponent<SeatMap>().SetSeats(activeSeats);
            SeatsChanged?.Invoke();
        }
    }
}
