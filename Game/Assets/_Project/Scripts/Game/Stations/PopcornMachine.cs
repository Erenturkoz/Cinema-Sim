using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    public class PopcornMachine : MonoBehaviour, IInteractable, IHoldUsable
    {
        [SerializeField] private Transform spillPoint;
        private AudioHub.LoopHandle pouring;
        private int pouredFrame = -1;
        private void LateUpdate()
        {
            if (Game.Paused) return;
            if (pouredFrame == Time.frameCount && !Game.Paused && !Game.InputLocked) return;
            pouring?.Stop();
            pouring = null;
        }
        private void OnDisable() { pouring?.Stop(); pouring = null; }
        private CinemaGame Game => CinemaGame.Instance;
        private Bucket HeldBucket(Interactor who) => who.Hand.Current == null ? null : who.Hand.Current.GetComponent<Bucket>();
        public string UseKey(Interactor who)
        {
            var bucket = HeldBucket(who);
            if (bucket == null) return "prompt.need_bucket";
            return bucket.Fill.IsFull ? "" : "prompt.fill"; // holding a full bucket under the spout only spills
        }
        public void HoldUse(Interactor who, float dt)
        {
            if (Game.Paused || Game.InputLocked || dt <= 0) return;
            var bucket = HeldBucket(who);
            if (bucket == null) return;
            who.Hand.GetComponent<PlayerArms>()?.UseLook("PourBucket");
            if (bucket.Pour(dt))
            {
                Dirt.Spawn(spillPoint.position);
                AudioHub.Instance?.Play(Sfx.Overflow, spillPoint.position);
            }
            if (bucket.Fill.IsFull) { pouring?.Stop(); pouring = null; return; }
            pouredFrame = Time.frameCount;
            pouring ??= AudioHub.Instance?.Loop(Sfx.PopcornPour, transform);
        }
        public string PromptKey(Interactor who)
        {
            if (Game.Flow.Phase != DayPhase.BoxOffice) return "";
            var bucket = HeldBucket(who);
            return bucket != null && bucket.Fill.IsFull && Game.Spawner.PopcornQueue.FrontReady ? "prompt.give_popcorn" : "";
        }
        public void Interact(Interactor who)
        {
            if (Game.Flow.Phase != DayPhase.BoxOffice || !Game.Spawner.PopcornQueue.FrontReady) return;
            var bucket = HeldBucket(who);
            if (bucket == null || !bucket.Fill.IsFull || !Game.Spawner.PopcornQueue.Front.TryGivePopcorn()) return;
            Game.Ledger.SellPopcorn();
            CashDrawer.NotifySale();
            who.Hand.GetComponent<PlayerArms>()?.Give(bucket);
            AudioHub.Instance?.Play(Sfx.Cash, transform.position);
            bucket.Consume();
        }
        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
