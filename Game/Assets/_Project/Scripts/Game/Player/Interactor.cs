using UnityEngine;

namespace Cinema.Game
{
    /// <summary>Looks at what is in front of the camera and forwards E / F presses to it.</summary>
    public class Interactor : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Hand hand;

        public Hand Hand => hand;
        public IInteractable Target { get; private set; }
        public string PromptKey { get; private set; } = "";
        public string AltPromptKey { get; private set; } = "";

        private void Update()
        {
            CinemaGame game = CinemaGame.Instance;
            Target = null; PromptKey = ""; AltPromptKey = "";
            if (game == null || game.InputLocked || game.Paused) return;

            int mask = ~(1 << GameLayers.PlayerIndex);
            if (Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit,
                    game.Config.InteractDistance, mask, QueryTriggerInteraction.Ignore))
                Target = hit.collider.GetComponentInParent<IInteractable>();
            if (Target == null) return;

            PromptKey = Target.PromptKey(this) ?? "";
            AltPromptKey = Target.AltPromptKey(this) ?? "";
            var map = game.Controls.FindActionMap("Gameplay");
            if (map["Interact"].WasPressedThisFrame()) Target.Interact(this);
            if (map["AltInteract"].WasPressedThisFrame()) Target.AltInteract(this);
        }
    }
}
