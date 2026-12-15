using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Cinema.Game
{
    public enum ToolType { None, Flashlight, Mop, Bucket, RepairKit }

    /// <summary>A pick-up tool. Sits at its home until taken; dropped tools go home when lost or unreachable.</summary>
    public class HeldTool : MonoBehaviour, IInteractable
    {
        public static readonly List<HeldTool> All = new List<HeldTool>();

        [SerializeField] private ToolType type;
        [SerializeField] private Vector3 heldLocalPosition;
        [SerializeField] private Vector3 heldLocalEuler;

        private Vector3 homePosition;
        private Quaternion homeRotation;
        private Transform homeParent;
        private Collider[] colliders;
        private Light heldLight;
        internal Light Beam => type == ToolType.Flashlight && IsHeld ? heldLight : null;

        public ToolType Type => type;
        public bool IsHeld { get; private set; }
        public Hand Holder { get; private set; }
        public Vector3 HomePosition => homePosition;
        /// <summary>The root box collider, used to check that a dropped tool fits.</summary>
        public BoxCollider Box { get; private set; }

        private void Awake()
        {
            homeParent = transform.parent;
            homePosition = transform.position;
            homeRotation = transform.rotation;
            colliders = GetComponentsInChildren<Collider>(true);
            Box = GetComponent<BoxCollider>();
            heldLight = GetComponentInChildren<Light>(true);
            if (heldLight != null) heldLight.enabled = false;
        }

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        private void Update()
        {
            if (IsHeld || CinemaGame.Instance == null) return;
            if (transform.position.y < CinemaGame.Instance.Config.ToolFloorY) ReturnHome();
        }

        public virtual void Use(bool pressed) { }

        public void SetVisualVisible(bool visible)
        {
            var visual = transform.Find("Visual");
            if (visual != null) visual.gameObject.SetActive(visible);
        }

        private void LateUpdate()
        {
            if (Beam != null && Holder != null)
            {
                Beam.transform.rotation = Holder.GetComponentInChildren<Camera>().transform.rotation;
                RefreshBeamLighting(Beam, CinemaGame.Instance.Config);
            }
        }

        public static void RefreshBeamLighting(Light beam, Cinema.Core.GameConfig config)
        {
            int mask = ~((1 << GameLayers.ToolIndex) | (1 << GameLayers.PlayerIndex) |
                (1 << GameLayers.PlayerArmsIndex) | Physics.IgnoreRaycastLayer);
            float distance = Physics.Raycast(beam.transform.position, beam.transform.forward, out var hit,
                config.FlashlightMeters, mask, QueryTriggerInteraction.Ignore) ? hit.distance : float.PositiveInfinity;
            beam.intensity = Cinema.Core.FlashlightPresentation.Intensity(distance, config);
            beam.innerSpotAngle = config.FlashlightInnerAngle;
        }

        internal void SetHeld(Hand hand, Transform anchor)
        {
            IsHeld = true;
            Holder = hand;
            SetCollidersEnabled(false);
            transform.SetParent(anchor, false);
            transform.localPosition = heldLocalPosition;
            transform.localRotation = Quaternion.Euler(heldLocalEuler);
            SetLayer(gameObject, GameLayers.PlayerArmsIndex);
            if (heldLight != null)
            {
                var config = CinemaGame.Instance.Config;
                heldLight.range = config.FlashlightMeters;
                heldLight.spotAngle = 2 * config.FlashlightHalfAngle;
                heldLight.gameObject.layer = 0; // the base camera must cull world light even though the held mesh is overlay-only
                heldLight.enabled = true;
            }
        }

        private void SetCollidersEnabled(bool on)
        {
            foreach (var c in colliders) c.enabled = on;
        }

        private void Release()
        {
            if (!IsHeld) return;
            SetVisualVisible(true);
            Hand hand = Holder;
            if (hand != null) hand.CancelUse(); // the tool must never miss its "released" signal
            IsHeld = false;
            Holder = null;
            if (hand != null) hand.Forget(this);
            if (heldLight != null) heldLight.enabled = false;
            transform.SetParent(null, true);
            SetLayer(gameObject, GameLayers.ToolIndex);
            // AfterCamera hides held renderers between camera renders; released world tools must not inherit that flag.
            foreach (var renderer in GetComponentsInChildren<Renderer>(true)) renderer.forceRenderingOff = false;
            SetCollidersEnabled(true);
        }

        private static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayer(child.gameObject, layer);
        }

        internal void Detach() => Release();

        public void DropAt(Vector3 position, float yaw)
        {
            Release();
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            // Interactor can raycast this frame, before the next physics step.
            Physics.SyncTransforms();
        }

        public void ReturnHome()
        {
            var bucket = GetComponent<Bucket>();
            if (bucket != null) { bucket.Consume(); return; } // a lost bucket has no individual home pose
            Release();
            transform.SetParent(homeParent, true);
            transform.SetPositionAndRotation(homePosition, homeRotation);
        }

        /// <summary>Called on every phase change: a tool nobody can walk up to goes back to its shelf.</summary>
        public void ReturnHomeIfUnreachable(float reachMeters)
        {
            if (IsHeld) return;
            var config = CinemaGame.Instance.Config;
            // Search at floor height as well: a counter top is not itself walkable.
            Vector3 ground = transform.position;
            if (Physics.Raycast(ground + Vector3.up * config.PlacementSkin, Vector3.down, out var hit,
                config.PlacementFloorProbeDepth, ~((1 << GameLayers.ToolIndex) | (1 << GameLayers.PlayerIndex) |
                (1 << GameLayers.CustomerIndex) | Physics.IgnoreRaycastLayer), QueryTriggerInteraction.Ignore))
                ground.y = hit.point.y;
            bool reachable = NavMesh.SamplePosition(ground, out var nav, reachMeters + config.BucketShelfHeight, NavMesh.AllAreas);
            if (reachable)
            {
                Vector3 horizontal = nav.position - transform.position;
                horizontal.y = 0;
                reachable = horizontal.magnitude <= reachMeters && Mathf.Abs(nav.position.y - transform.position.y) <= config.InteractDistance;
            }
            if (!reachable) ReturnHome();
        }

        public string PromptKey(Interactor who)
        {
            if (IsHeld) return "";
            if (who.Hand.Held != ToolType.None) return "prompt.hands_full";
            var bucket = GetComponent<Bucket>();
            return bucket != null && bucket.Fill.IsFull ? "prompt.take_full_bucket" : "prompt.take_tool";
        }

        public void Interact(Interactor who) { who.Hand.TryTake(this); }
        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
