using UnityEngine;

namespace Cinema.Game
{
    /// <summary>Purely visual sale pulse; restarting keeps the current pose as its origin.</summary>
    public class CashDrawer : MonoBehaviour
    {
        private Vector3 closed, from;
        private float started;
        private bool moving;
        private void Awake() => closed = transform.localPosition;
        public static void NotifySale()
        {
            foreach (var drawer in FindObjectsByType<CashDrawer>(FindObjectsSortMode.None)) drawer.Sale();
        }
        public void Sale()
        {
            from = transform.localPosition;
            started = Time.time;
            moving = true;
        }
        private void Update()
        {
            if (!moving) return;
            var c = CinemaGame.Instance.Config;
            float t = Time.time - started;
            Vector3 open = closed + Vector3.forward * c.CashDrawerMeters;
            if (t < c.CashDrawerOutSeconds) transform.localPosition = Vector3.Lerp(from, open, t / c.CashDrawerOutSeconds);
            else if (t < c.CashDrawerOutSeconds + c.CashDrawerWaitSeconds) transform.localPosition = open;
            else
            {
                float back = (t - c.CashDrawerOutSeconds - c.CashDrawerWaitSeconds) / c.CashDrawerBackSeconds;
                transform.localPosition = Vector3.Lerp(open, closed, back);
                if (back >= 1) moving = false;
            }
        }
        private void OnDisable() { if (moving) transform.localPosition = closed; moving = false; }
    }
}
