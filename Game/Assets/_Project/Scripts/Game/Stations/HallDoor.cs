using UnityEngine;

namespace Cinema.Game
{
    public class HallDoor : MonoBehaviour, IInteractable
    {
        private Quaternion closed;
        private float swing;
        public bool IsOpen { get; private set; }
        private void Awake() => closed = transform.localRotation;
        private void Update()
        {
            var game = CinemaGame.Instance;
            if (!IsOpen || game.Paused) return;
            swing = Mathf.Min(1, swing + Time.deltaTime / game.Config.DoorSwingSeconds);
            transform.localRotation = closed * Quaternion.Euler(0, -game.Config.DoorSwingDegrees * swing, 0);
        }
        public void Close()
        {
            IsOpen = false;
            swing = 0;
            transform.localRotation = closed;
            GetComponent<Collider>().enabled = true;
        }
        public string PromptKey(Interactor who) => IsOpen ? "" : "prompt.open_door";
        public void Interact(Interactor who)
        {
            if (IsOpen) return;
            IsOpen = true;
            GetComponent<Collider>().enabled = false;
            foreach (var customer in CinemaGame.Instance.Spawner.Customers) customer.EnterHall();
        }
        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
