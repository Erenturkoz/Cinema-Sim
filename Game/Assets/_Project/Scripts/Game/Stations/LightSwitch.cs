using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    public class LightSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] private Light[] hallLights;
        [SerializeField] private Transform toggle;
        public Transform Toggle => toggle;
        public bool On { get; private set; } = true;
        private void Start() => SetOn(On);
        public void SetOn(bool on)
        {
            On = on;
            foreach (var light in hallLights) light.enabled = on;
            if (toggle != null)
                toggle.localRotation = Quaternion.Euler(on ? 0 : CinemaGame.Instance.Config.LightSwitchOffDegrees, 0, 0);
        }
        public string PromptKey(Interactor who) => "prompt.lights";
        public void Interact(Interactor who)
        {
            var game = CinemaGame.Instance;
            if (game.Flow.Phase == DayPhase.Film)
            {
                game.ShowMessage("msg.film_running");
                return;
            }
            SetOn(!On);
        }
        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
