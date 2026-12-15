using Cinema.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cinema.Game
{
    /// <summary>First person walking, running and looking. Also drives the hand's use and drop keys.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private Transform eye;
        [SerializeField] private Hand hand;

        private CharacterController body;
        private SceneLayout layout;
        private float pitch;
        private float fall;

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            body.minMoveDistance = 0f; // tiny per-frame moves (very high frame rates) must still count
            eye.localPosition = new Vector3(0, CinemaGame.Instance.Config.EyeHeight, 0);
        }

        private void Update()
        {
            CinemaGame game = CinemaGame.Instance;
            if (game == null) return;
            GameConfig config = game.Config;
            var map = game.Controls.FindActionMap("Gameplay");
            bool locked = game.InputLocked || game.Paused;

            Vector2 move = locked ? Vector2.zero : Vector2.ClampMagnitude(map["Move"].ReadValue<Vector2>(), 1f);
            float speed = map["Sprint"].IsPressed() ? config.RunSpeed : config.WalkSpeed;

            if (!locked)
            {
                Vector2 look = map["Look"].ReadValue<Vector2>() * config.MouseSensitivity;
                transform.Rotate(0, look.x, 0);
                pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
                eye.localRotation = Quaternion.Euler(pitch, 0, 0);

                if (map["Drop"].WasPressedThisFrame()) hand.Drop();
                if (map["Use"].WasPressedThisFrame()) hand.Use(true);
                if (map["Use"].WasReleasedThisFrame()) hand.Use(false);
            }

            if (locked) return;
            fall = body.isGrounded ? -2f : fall - config.Gravity * Time.deltaTime;
            Vector3 velocity = transform.TransformDirection(new Vector3(move.x, 0, move.y)) * speed;
            velocity.y = fall;
            body.Move(velocity * Time.deltaTime);

            if (transform.position.y < config.PlayerFloorY) RespawnAtBoxOffice();
        }

        private void RespawnAtBoxOffice()
        {
            if (layout == null) layout = FindFirstObjectByType<SceneLayout>();
            if (layout == null) return;
            TeleportTo(layout.BoxOfficeStand.position, layout.BoxOfficeStand.eulerAngles.y);
        }

        /// <summary>Moves the player without the controller fighting the new position.</summary>
        public void TeleportTo(Vector3 position, float yaw)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            body.enabled = true;
            fall = 0;
            pitch = 0;
            eye.localRotation = Quaternion.identity;
        }

        /// <summary>Turns the view to a world point (used by tests and scripted moments).</summary>
        public void LookAt(Vector3 worldPoint)
        {
            Vector3 flat = worldPoint - transform.position; flat.y = 0;
            if (flat.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(flat);
            Vector3 local = eye.parent.InverseTransformPoint(worldPoint) - eye.localPosition;
            pitch = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
            eye.localRotation = Quaternion.Euler(pitch, 0, 0);
        }
    }
}
