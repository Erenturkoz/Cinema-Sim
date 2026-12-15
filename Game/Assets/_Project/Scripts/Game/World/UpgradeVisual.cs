using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    public sealed class UpgradeVisual : MonoBehaviour
    {
        public Upgrade upgrade;
        public GameObject before, after;

        public void Apply(bool active)
        {
            if (before != null) before.SetActive(!active);
            after.SetActive(active);
        }
    }
}
