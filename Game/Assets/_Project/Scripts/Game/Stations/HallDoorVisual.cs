using UnityEngine;

namespace Cinema.Game
{
    /// <summary>The thicker delivered handles swing clear of the old opening. Gameplay hinge and collider do not change.</summary>
    public class HallDoorVisual : MonoBehaviour
    {
        private HallDoor door;
        private Quaternion closedRoot;

        private void Awake()
        {
            door = GetComponentInParent<HallDoor>();
            closedRoot = door.transform.localRotation;
        }

        private void LateUpdate()
        {
            var game = CinemaGame.Instance;
            if (game == null || door == null) return;
            float swing = door.IsOpen ? Mathf.Clamp01(Quaternion.Angle(closedRoot, door.transform.localRotation) /
                game.Config.DoorSwingDegrees) : 0;
            transform.localRotation = Quaternion.Euler(0, -game.Config.DoorVisualClearanceDegrees * swing, 0);
        }
    }
}
