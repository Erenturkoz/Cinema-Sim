using UnityEngine;

namespace Cinema.Game
{
    /// <summary>Looks at what is in front of the camera and forwards E / F presses to it.</summary>
    [DefaultExecutionOrder(10)] // Read the hand after PlayerController has forwarded this frame's input.
    public class Interactor : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Hand hand;

        public Hand Hand => hand;
        public IInteractable Target { get; private set; }
        public string PromptKey { get; private set; } = "";
        public string AltPromptKey { get; private set; } = "";
        public string UsePromptKey { get; private set; } = "";

        private void Update()
        {
            CinemaGame game = CinemaGame.Instance;
            Target = null; PromptKey = ""; AltPromptKey = ""; UsePromptKey = "";
            if (game == null || game.InputLocked || game.Paused) return;

            int mask = ~(1 << GameLayers.PlayerIndex);
            IHoldUsable usable = null;
            if (Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit,
                    game.Config.InteractDistance, mask, QueryTriggerInteraction.Ignore))
            {
                Target = hit.collider.GetComponentInParent<IInteractable>();
                usable = hit.collider.GetComponentInParent<IHoldUsable>();
            }
            if (usable != null)
            {
                UsePromptKey = usable.UseKey(this) ?? "";
                if (hand.UsePressed) usable.HoldUse(this, Time.deltaTime);
            }
            if (Target == null) return;

            PromptKey = Target.PromptKey(this) ?? "";
            AltPromptKey = Target.AltPromptKey(this) ?? "";
            var map = game.Controls.FindActionMap("Gameplay");
            if (map["Interact"].WasPressedThisFrame())
            {
                if (PromptKey.Length > 0) hand.GetComponent<PlayerArms>()?.Interact();
                Target.Interact(this);
            }
            if (map["AltInteract"].WasPressedThisFrame()) Target.AltInteract(this);
        }
    }
}
