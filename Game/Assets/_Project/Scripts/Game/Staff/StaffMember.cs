using UnityEngine;

namespace Cinema.Game
{
    // Staff share the customer rig and clips, but none of the customer gameplay components.
    public abstract class StaffMember : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        private string playing;
        public bool Working { get; protected set; }
        protected CinemaGame Game { get; private set; }

        protected virtual void Awake()
        {
            Game = CinemaGame.Instance;
            Pose("Idle");
        }

        protected void Pose(string clip, float speed = 1)
        {
            if (animator == null) return;
            animator.speed = speed;
            if (clip == playing) return;
            playing = clip;
            animator.CrossFadeInFixedTime(clip, .15f);
        }
    }
}
