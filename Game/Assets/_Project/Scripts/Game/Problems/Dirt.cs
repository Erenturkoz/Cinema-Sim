using System.Collections.Generic;
using UnityEngine;

namespace Cinema.Game
{
    public class Dirt : MonoBehaviour, IHoldUsable
    {
        private static readonly List<Dirt> all = new List<Dirt>();
        public static IReadOnlyList<Dirt> All => all;
        private float cleaned;
        private bool removed;
        private Transform visual;
        public bool InHall { get; private set; }
        internal static void ResetRegistry() => all.Clear();
        private void Awake() => visual = transform.Find("Visual");
        private void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        private void OnDisable() => all.Remove(this);
        public static Dirt Spawn(Vector3 position)
        {
            var session = FilmSession.Instance;
            var dirt = Instantiate(session.DirtPrefab, position + Vector3.up * .02f, Quaternion.identity, null).GetComponent<Dirt>();
            Vector3 min = session.HallBounds.min, max = session.HallBounds.max;
            dirt.InHall = position.x >= min.x && position.x <= max.x &&
                position.y >= min.y && position.y <= max.y && position.z >= min.z && position.z <= max.z;
            return dirt;
        }
        public string UseKey(Interactor who) => who.Hand.Held == ToolType.Mop ? "prompt.clean" : "prompt.need_mop";
        public void HoldUse(Interactor who, float dt)
        {
            var game = CinemaGame.Instance;
            if (who.Hand.Held == ToolType.Mop && !game.Paused && !game.InputLocked) Clean(dt);
        }
        public void Clean(float dt)
        {
            if (removed || dt <= 0) return;
            cleaned += dt;
            float remaining = Mathf.Clamp01(1 - cleaned / CinemaGame.Instance.Config.DirtCleanSeconds);
            visual.localScale = new Vector3(remaining, 1, remaining);
            if (remaining > 0) return;
            removed = true;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
