using UnityEngine;

namespace Cinema.Game
{
    /// <summary>Named markers of the cinema so other scripts never need Find calls.</summary>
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
        public Seat[] Seats;
        public GameObject CustomerPrefab;
    }
}
