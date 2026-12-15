using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    [RequireComponent(typeof(HeldTool))]
    public class Bucket : MonoBehaviour
    {
        [SerializeField] private Transform content;
        private Vector3 fullSize;
        public PopcornFill Fill { get; private set; }

        private void Awake()
        {
            Fill = new PopcornFill(CinemaGame.Instance.Config, CinemaGame.Instance.Balance.PopcornFillSeconds);
            fullSize = content.localScale;
            UpdateVisual();
        }

        // Returns true only for the first overflow; the bucket remains full afterwards.
        public bool Pour(float dt)
        {
            bool wasFull = Fill.IsFull;
            bool overflow = Fill.Tick(dt);
            if (!wasFull && Fill.IsFull) CinemaGame.Instance.Ledger.FillBucket();
            UpdateVisual();
            return overflow;
        }

        private void UpdateVisual()
        {
            float fill = Mathf.Clamp01(Fill.Fill);
            content.gameObject.SetActive(fill > 0);
            content.localScale = new Vector3(fullSize.x, fullSize.y * fill, fullSize.z);
            content.localPosition = Vector3.up * (0.02f + fullSize.y * fill * .5f);
        }

        public void Consume()
        {
            var tool = GetComponent<HeldTool>();
            tool.Detach();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
