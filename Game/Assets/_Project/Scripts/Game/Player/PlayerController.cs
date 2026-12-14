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
        [SerializeField] private float lookDegreesPerPixel = 0.1f;

        private CharacterController body;
        private float pitch;
        private float fall;

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            body.minMoveDistance = 0f; // tiny per-frame moves (very high frame rates) must still count
            eye.localPosition = new Vector3(0, CinemaGame.Instance != null ? CinemaGame.Instance.Config.EyeHeight : 1.6f, 0);
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            CinemaGame game = CinemaGame.Instance;
            if (game == null) return;
            var map = game.Controls.FindActionMap("Gameplay");
            bool locked = game.InputLocked || game.Paused;

            Vector2 move = locked ? Vector2.zero : Vector2.ClampMagnitude(map["Move"].ReadValue<Vector2>(), 1f);
            float speed = map["Sprint"].IsPressed() ? game.Config.RunSpeed : game.Config.WalkSpeed;

            if (!locked)
            {
                Vector2 look = map["Look"].ReadValue<Vector2>() * lookDegreesPerPixel;
                transform.Rotate(0, look.x, 0);
                pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
                eye.localRotation = Quaternion.Euler(pitch, 0, 0);

                if (map["Drop"].WasPressedThisFrame()) hand.Drop();
                if (map["Use"].WasPressedThisFrame()) hand.Use(true);
                if (map["Use"].WasReleasedThisFrame()) hand.Use(false);
            }

            fall = body.isGrounded ? -2f : fall - 20f * Time.deltaTime;
            Vector3 velocity = transform.TransformDirection(new Vector3(move.x, 0, move.y)) * speed;
            velocity.y = fall;
            body.Move(velocity * Time.deltaTime);
        }

        /// <summary>Moves the player without the controller fighting the new position.</summary>
        public void TeleportTo(Vector3 position, float yaw)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            body.enabled = true;
            fall = 0;
        }
    }
}
