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
        private AudioHub.LoopHandle mopping;
        private int cleanedFrame = -1;
        public bool InHall { get; private set; }
        public event System.Action<Dirt> Cleaned;
        internal static void ResetRegistry() => all.Clear();
        private void Awake() => visual = transform.Find("Visual");
        private void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        private void OnDisable() { all.Remove(this); mopping?.Stop(); mopping = null; }
        private void LateUpdate()
        {
            var game = CinemaGame.Instance;
            if (game.Paused) return;
            if (cleanedFrame == Time.frameCount && !game.Paused && !game.InputLocked) return;
            mopping?.Stop();
            mopping = null;
        }
        public static Dirt Spawn(Vector3 position, bool jitter = true)
        {
            var session = FilmSession.Instance;
            var game = CinemaGame.Instance;
            // A random yaw and a small offset keep patches that land on the same spot from stacking invisibly.
            float angle = (float)game.Random.NextDouble() * Mathf.PI * 2f;
            float radius = jitter ? (float)game.Random.NextDouble() * game.Config.DirtSpawnJitter : 0;
            Vector3 spot = position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius + Vector3.up * .02f;
            Quaternion yaw = Quaternion.Euler(0, (float)game.Random.NextDouble() * 360f, 0);
            var dirt = Instantiate(session.DirtPrefab, spot, yaw, null).GetComponent<Dirt>();
            Vector3 min = session.HallBounds.min, max = session.HallBounds.max;
            dirt.InHall = position.x >= min.x && position.x <= max.x &&
                position.y >= min.y && position.y <= max.y && position.z >= min.z && position.z <= max.z;
            return dirt;
        }
        public string UseKey(Interactor who) => who.Hand.Held == ToolType.Mop ? "prompt.clean" : "prompt.need_mop";
        public void HoldUse(Interactor who, float dt)
        {
            var game = CinemaGame.Instance;
            if (who.Hand.Held == ToolType.Mop && !game.Paused && !game.InputLocked)
            {
                who.Hand.GetComponent<PlayerArms>()?.UseLook("MopUse");
                Clean(dt);
            }
        }
        public void Clean(float dt) => Clean(dt, CinemaGame.Instance.Config.DirtCleanSeconds);

        internal void Clean(float dt, float duration)
        {
            if (removed || dt <= 0) return;
            cleanedFrame = Time.frameCount;
            mopping ??= AudioHub.Instance?.Loop(Sfx.Mop, transform);
            cleaned += dt / duration;
            float remaining = Mathf.Clamp01(1 - cleaned);
            visual.localScale = new Vector3(remaining, 1, remaining);
            if (remaining > 0) return;
            removed = true;
            Cleaned?.Invoke(this);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
