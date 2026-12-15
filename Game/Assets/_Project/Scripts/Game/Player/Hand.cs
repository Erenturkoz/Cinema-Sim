using UnityEngine;

namespace Cinema.Game
{
    /// <summary>The player's single hand slot. One tool at a time.</summary>
    public class Hand : MonoBehaviour
    {
        [SerializeField] private Transform anchor;
        [SerializeField] private Transform eye;

        private HeldTool current;
        private bool usePressed;
        private LineRenderer marker;
        private Material markerMaterial;
        private bool placementFailureShown;
        public bool HasPlacementPreview { get; private set; }
        public Vector3 PlacementPosition { get; private set; }
        public float PlacementYaw { get; private set; }

        public ToolType Held => current != null ? current.Type : ToolType.None;
        public HeldTool Current => current;
        public bool UsePressed => usePressed;

        private static int PlacementMask => ~((1 << GameLayers.PlayerIndex) | Physics.IgnoreRaycastLayer);

        private void Update()
        {
            CinemaGame game = CinemaGame.Instance;
            if (usePressed && game != null && (game.InputLocked || game.Paused)) CancelUse();
            HasPlacementPreview = false;
            if (current != null && game != null && !game.InputLocked && !game.Paused &&
                TryPlacement(out Vector3 position, out float yaw))
            {
                HasPlacementPreview = true;
                PlacementPosition = position;
                PlacementYaw = yaw;
                placementFailureShown = false;
                DrawMarker(position, yaw);
            }
            if (marker != null) marker.enabled = HasPlacementPreview;
        }

        public bool TryTake(HeldTool tool)
        {
            if (tool == null || tool.IsHeld || current != null) return false;
            GetComponent<PlayerArms>()?.CancelAction();
            current = tool;
            placementFailureShown = false;
            tool.SetHeld(this, anchor);
            return true;
        }

        /// <summary>Uses the same validated surface pose as the preview. No fit means keep holding.</summary>
        public void Drop()
        {
            if (current == null) return;
            Physics.SyncTransforms();
            if (!TryPlacement(out Vector3 position, out float yaw))
            {
                HasPlacementPreview = false;
                if (marker != null) marker.enabled = false;
                if (!placementFailureShown)
                {
                    placementFailureShown = true;
                    CinemaGame.Instance.ShowMessage("msg.cannot_place");
                }
                return;
            }
            current.DropAt(position, yaw);
            HasPlacementPreview = false;
            if (marker != null) marker.enabled = false;
        }

        private bool TryPlacement(out Vector3 position, out float yaw)
        {
            position = default;
            yaw = transform.eulerAngles.y + 180f;
            var config = CinemaGame.Instance.Config;
            if (Physics.Raycast(eye.position, eye.forward, out var aimed, config.InteractDistance,
                PlacementMask, QueryTriggerInteraction.Ignore))
            {
                if (Surface(aimed) && Search(aimed.point, false, out position, out yaw)) return true;
                // Looking at an already stored item still searches the surface beside it.
                var existing = aimed.collider.GetComponentInParent<HeldTool>();
                if (existing != null)
                {
                    Vector3 beside = existing.transform.position;
                    beside.y = existing.Box.bounds.min.y - config.PlacementSkin;
                    if (Search(beside, false, out position, out yaw)) return true;
                }
                // Looking just over a shelf at the wall behind it still means that shelf.
                else if (!Surface(aimed))
                {
                    Vector3 above = aimed.point + aimed.normal * config.PlacementSearchStep + Vector3.up * config.PlacementSupportTolerance;
                    if (Physics.Raycast(above, Vector3.down, out var below, config.PlacementBelowAimMeters, PlacementMask,
                        QueryTriggerInteraction.Ignore) && Surface(below) && Search(below.point, false, out position, out yaw)) return true;
                }
            }

            Vector3 flat = eye.forward; flat.y = 0;
            flat = flat.sqrMagnitude < 0.0001f ? transform.forward : flat.normalized;
            float reach = Mathf.Min(config.DropDistance, config.InteractDistance);
            for (int i = 0; i <= config.PlacementSearchRings; i++)
            {
                Vector3 spot = transform.position + flat * (reach * (1f - (float)i / config.PlacementSearchRings));
                if (Search(spot, true, out position, out yaw)) return true;
            }
            return false;
        }

        private static bool Surface(RaycastHit hit) =>
            hit.normal.y >= CinemaGame.Instance.Config.PlacementMinUpNormal &&
            hit.collider.GetComponentInParent<HeldTool>() == null && hit.collider.GetComponentInParent<Customer>() == null;

        private float FacingYaw(Vector3 point)
        {
            Vector3 towardPlayer = transform.position - point;
            towardPlayer.y = 0;
            return towardPlayer.sqrMagnitude > .0001f ? Quaternion.LookRotation(towardPlayer).eulerAngles.y : transform.eulerAngles.y + 180f;
        }

        private bool Search(Vector3 point, bool floorOnly, out Vector3 position, out float yaw)
        {
            var config = CinemaGame.Instance.Config;
            for (int ring = 0; ring <= config.PlacementSearchRings; ring++)
            for (int x = -ring; x <= ring; x++)
            for (int z = -ring; z <= ring; z++)
            {
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) != ring) continue;
                Vector3 candidate = point + new Vector3(x, 0, z) * config.PlacementSearchStep;
                float height = floorOnly ? config.PlacementFloorProbeHeight : config.PlacementSupportTolerance;
                float depth = floorOnly ? config.PlacementFloorProbeDepth : config.PlacementSupportTolerance * 2;
                if (!Physics.Raycast(candidate + Vector3.up * height, Vector3.down,
                    out var support, depth, PlacementMask, QueryTriggerInteraction.Ignore) || !Surface(support)) continue;
                // Probe each floor candidate separately: the centre may be covered by a station or another item.
                if (floorOnly ? support.point.y > transform.position.y + config.PlacementSupportTolerance :
                    Mathf.Abs(support.point.y - point.y) > config.PlacementSupportTolerance) continue;
                float facing = FacingYaw(support.point);
                for (int turn = 0; turn < 2; turn++)
                {
                    yaw = facing + turn * 90f;
                    if (Fits(support.point, Quaternion.Euler(0, yaw, 0), out position)) return true;
                }
            }
            position = default;
            yaw = default;
            return false;
        }

        private bool Fits(Vector3 surface, Quaternion rotation, out Vector3 position)
        {
            var config = CinemaGame.Instance.Config;
            Vector3 size = Vector3.Scale(current.Box.size, current.transform.lossyScale);
            Vector3 center = Vector3.Scale(current.Box.center, current.transform.lossyScale);
            position = surface + Vector3.up * (size.y / 2 - center.y + config.PlacementSkin);
            Vector3 boxCenter = position + rotation * center;
            if (Vector3.Distance(eye.position, surface) > config.InteractDistance) return false;
            if (Physics.CheckBox(boxCenter, size / 2 + Vector3.one * (config.PlacementSkin / 2), rotation,
                PlacementMask, QueryTriggerInteraction.Ignore)) return false;
            if (Physics.Linecast(eye.position, boxCenter, PlacementMask, QueryTriggerInteraction.Ignore)) return false;
            // All four corners must be supported: no floating over the edge of a narrow shelf.
            foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                Vector3 corner = position + rotation * (center + new Vector3(x * size.x / 2, -size.y / 2, z * size.z / 2));
                if (!Physics.Raycast(corner + Vector3.up * config.PlacementSupportTolerance, Vector3.down, out var hit,
                    config.PlacementSupportTolerance * 2 + config.PlacementSkin, PlacementMask, QueryTriggerInteraction.Ignore) || !Surface(hit) ||
                    Mathf.Abs(hit.point.y - surface.y) > config.PlacementSupportTolerance) return false;
            }
            return true;
        }

        private void DrawMarker(Vector3 position, float yaw)
        {
            var config = CinemaGame.Instance.Config;
            if (marker == null)
            {
                var go = new GameObject("PlacementMarker");
                go.transform.SetParent(transform, false);
                marker = go.AddComponent<LineRenderer>();
                markerMaterial = new Material(Shader.Find("Sprites/Default"));
                marker.sharedMaterial = markerMaterial;
                marker.loop = true;
                marker.useWorldSpace = true;
                marker.positionCount = 4;
                marker.startWidth = marker.endWidth = config.PlacementMarkerWidth;
                marker.startColor = marker.endColor = new Color(1, 1, 1, config.PlacementMarkerOpacity);
                marker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                marker.receiveShadows = false;
            }
            Vector3 half = Vector3.Scale(current.Box.size, current.transform.lossyScale) / 2;
            Vector3 center = Vector3.Scale(current.Box.center, current.transform.lossyScale);
            var rotation = Quaternion.Euler(0, yaw, 0);
            marker.SetPositions(new[] {
                position + rotation * (center + new Vector3(-half.x, -half.y, -half.z)),
                position + rotation * (center + new Vector3(half.x, -half.y, -half.z)),
                position + rotation * (center + new Vector3(half.x, -half.y, half.z)),
                position + rotation * (center + new Vector3(-half.x, -half.y, half.z)) });
        }

        private void OnDestroy() { if (markerMaterial != null) Destroy(markerMaterial); }

        internal void Forget(HeldTool tool)
        {
            if (current != tool) return;
            current = null;
            placementFailureShown = false;
            HasPlacementPreview = false;
            if (marker != null) marker.enabled = false;
        }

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
