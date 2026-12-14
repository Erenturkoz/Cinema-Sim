using UnityEngine;

namespace Cinema.Game
{
    /// <summary>The player's single hand slot. One tool at a time.</summary>
    public class Hand : MonoBehaviour
    {
        [SerializeField] private Transform anchor;
        [SerializeField] private Transform eye;
        [SerializeField] private LayerMask groundMask = ~0;

        private HeldTool current;

        public ToolType Held => current != null ? current.Type : ToolType.None;
        public HeldTool Current => current;

        public bool TryTake(HeldTool tool)
        {
            if (tool == null || tool.IsHeld || current != null) return false;
            current = tool;
            tool.SetHeld(this, anchor);
            return true;
        }

        public void Drop()
        {
            if (current == null) return;
            HeldTool tool = current;
            Vector3 flat = eye.forward; flat.y = 0;
            flat = flat.sqrMagnitude < 0.0001f ? transform.forward : flat.normalized;
            Vector3 spot = transform.position + flat * 1.0f;
            int mask = groundMask & ~((1 << GameLayers.ToolIndex) | (1 << GameLayers.PlayerIndex) | (1 << GameLayers.CustomerIndex));
            if (!Physics.Raycast(spot + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 6f, mask, QueryTriggerInteraction.Ignore))
                spot = transform.position;
            else
                spot = hit.point;
            tool.DropAt(spot, transform.eulerAngles.y);
        }

        internal void Forget(HeldTool tool) { if (current == tool) current = null; }

        public void Use(bool pressed) { if (current != null) current.Use(pressed); }
    }
}
