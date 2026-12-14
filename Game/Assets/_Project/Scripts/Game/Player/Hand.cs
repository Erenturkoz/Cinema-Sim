using UnityEngine;

namespace Cinema.Game
{
    /// <summary>The player's single hand slot. One tool at a time.</summary>
    public class Hand : MonoBehaviour
    {
        private const float ProbeRadius = 0.15f;
        private const float ChestHeight = 1.0f;

        [SerializeField] private Transform anchor;
        [SerializeField] private Transform eye;

        private HeldTool current;
        private bool usePressed;

        public ToolType Held => current != null ? current.Type : ToolType.None;
        public HeldTool Current => current;
        public bool UsePressed => usePressed;

        private static int SolidMask =>
            ~((1 << GameLayers.ToolIndex) | (1 << GameLayers.PlayerIndex) | (1 << GameLayers.CustomerIndex));

        private void Update()
        {
            CinemaGame game = CinemaGame.Instance;
            if (usePressed && game != null && (game.InputLocked || game.Paused)) CancelUse();
        }

        public bool TryTake(HeldTool tool)
        {
            if (tool == null || tool.IsHeld || current != null) return false;
            current = tool;
            tool.SetHeld(this, anchor);
            return true;
        }

        /// <summary>Puts the tool in front of the player, never inside a wall, a station or behind a closed door.</summary>
        public void Drop()
        {
            if (current == null) return;
            HeldTool tool = current;
            Vector3 flat = eye.forward; flat.y = 0;
            flat = flat.sqrMagnitude < 0.0001f ? transform.forward : flat.normalized;
            float yaw = transform.eulerAngles.y;

            Vector3 size = tool.Box != null ? tool.Box.size : Vector3.one * 0.2f;
            Vector3 center = tool.Box != null ? tool.Box.center : Vector3.zero;
            // Long tools lie across the player's view so they poke out sideways, not into what is ahead.
            if (size.z > size.x) yaw += 90f;
            float forwardHalf = (size.z > size.x ? size.x : size.z) * 0.5f;
            Quaternion rotation = Quaternion.Euler(0, yaw, 0);

            float reach = CinemaGame.Instance.Config.DropDistance;
            Vector3 origin = transform.position + Vector3.up * ChestHeight;
            if (Physics.SphereCast(origin, ProbeRadius, flat, out RaycastHit wall, reach + forwardHalf, SolidMask, QueryTriggerInteraction.Ignore))
                reach = Mathf.Max(0f, wall.distance - forwardHalf);

            foreach (float distance in new[] { reach, reach * 0.5f, 0f })
            {
                Vector3 spot = transform.position + flat * distance;
                if (!Physics.Raycast(spot + Vector3.up * 1.5f, Vector3.down, out RaycastHit floor, 6f, SolidMask, QueryTriggerInteraction.Ignore))
                    continue;
                Vector3 boxCenter = floor.point + rotation * center + Vector3.up * 0.01f;
                if (Physics.CheckBox(boxCenter, size * 0.475f, rotation, SolidMask, QueryTriggerInteraction.Ignore))
                    continue;
                tool.DropAt(floor.point, yaw);
                return;
            }
            tool.DropAt(transform.position, yaw);
        }

        internal void Forget(HeldTool tool) { if (current == tool) current = null; }

        public void Use(bool pressed)
        {
            if (current == null || usePressed == pressed) return;
            usePressed = pressed;
            current.Use(pressed);
        }

        /// <summary>Sends the missing "released" signal, if the use button is still counted as down.</summary>
        public void CancelUse()
        {
            if (!usePressed) return;
            usePressed = false;
            if (current != null) current.Use(false);
        }
    }
}
