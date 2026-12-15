using UnityEngine;

namespace Cinema.Game
{
    public class PhoneTalk : MonoBehaviour
    {
        [SerializeField] private GameObject screen;
        [SerializeField] private Light glow;
        [SerializeField] private GameObject talkingIcon;
        public bool IsTalking => screen.activeSelf;

        internal void SetTalking(bool talking)
        {
            screen.SetActive(talking);
            if (!talking)
            {
                talkingIcon.SetActive(false);
                return;
            }
            var config = CinemaGame.Instance.Config;
            glow.range = config.PhoneLightRange;
            glow.intensity = config.PhoneLightIntensity;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (!IsTalking) return;
            var game = CinemaGame.Instance;
            var eye = game.Spawner.View;
            bool near = Vector3.Distance(eye.position, transform.position) <= game.Config.PhoneIconMeters;
            if (talkingIcon.activeSelf != near) talkingIcon.SetActive(near);
            if (near) talkingIcon.transform.rotation = eye.rotation;
        }
    }
}
