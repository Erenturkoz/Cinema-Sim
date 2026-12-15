using UnityEngine;

namespace Cinema.Game
{
    public class HallDoor : MonoBehaviour, IInteractable
    {
        private Quaternion closed;
        private float swing;
        private bool solidifyWhenClear;
        public bool IsOpen { get; private set; }
        private void Awake() => closed = transform.localRotation;
        private void Update()
        {
            var game = CinemaGame.Instance;
            if (solidifyWhenClear && !PlayerInDoorway()) { solidifyWhenClear = false; GetComponent<Collider>().enabled = true; }
            if (!IsOpen || game.Paused) return;
            swing = Mathf.Min(1, swing + Time.deltaTime / game.Config.DoorSwingSeconds);
            transform.localRotation = closed * Quaternion.Euler(0, -game.Config.DoorSwingDegrees * swing, 0);
        }
        public void Close()
        {
            IsOpen = false;
            swing = 0;
            transform.localRotation = closed;
            // A solid door switching on inside the player would trap or shove them: wait until the doorway is empty.
            solidifyWhenClear = PlayerInDoorway();
            GetComponent<Collider>().enabled = !solidifyWhenClear;
        }

        private bool PlayerInDoorway()
        {
            var box = GetComponent<BoxCollider>();
            Physics.SyncTransforms();
            Vector3 half = Vector3.Scale(box.size, transform.lossyScale) * .5f;
            return Physics.CheckBox(transform.TransformPoint(box.center), half, transform.rotation,
                1 << GameLayers.PlayerIndex, QueryTriggerInteraction.Ignore);
        }
        public string PromptKey(Interactor who) => IsOpen ? "" : "prompt.open_door";
        public void Interact(Interactor who)
        {
            if (IsOpen) return;
            IsOpen = true;
            AudioHub.Instance?.Play(Sfx.DoorOpen, transform.position);
            solidifyWhenClear = false;
            GetComponent<Collider>().enabled = false;
            var spawner = CinemaGame.Instance.Spawner;
            foreach (var customer in spawner.Customers) customer.EnterHall();
            spawner.DoorOpened();
        }
        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
