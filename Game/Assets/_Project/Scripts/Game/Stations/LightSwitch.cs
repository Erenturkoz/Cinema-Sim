using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    public class LightSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] private Light[] hallLights;
        public bool On { get; private set; } = true;
        public void SetOn(bool on)
        {
            On = on;
            foreach (var light in hallLights) light.enabled = on;
        }
        public string PromptKey(Interactor who) => "prompt.lights";
        public void Interact(Interactor who)
        {
            var game = CinemaGame.Instance;
            if (game.Flow.Phase != DayPhase.BoxOffice && game.Flow.Phase != DayPhase.Cleanup)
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
