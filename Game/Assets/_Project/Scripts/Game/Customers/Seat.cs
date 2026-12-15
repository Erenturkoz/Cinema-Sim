using UnityEngine;

namespace Cinema.Game
{
    /// <summary>One chair. StandPoint is the NavMesh spot in front of it; SitPoint is where the customer sits.</summary>
    public class Seat : MonoBehaviour
    {
        public string Name => ((char)('A' + Row)).ToString() + (Column + 1);
        public int Row;
        public int Column;
        public Transform StandPoint;
        public Transform SitPoint;
        public bool Occupied;
    }
}
