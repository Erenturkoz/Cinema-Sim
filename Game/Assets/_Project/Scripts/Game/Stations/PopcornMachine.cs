using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    public class PopcornMachine : MonoBehaviour, IInteractable, IHoldUsable
    {
        [SerializeField] private Transform spillPoint;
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
            if (bucket != null && bucket.Pour(dt)) Dirt.Spawn(spillPoint.position);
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
            bucket.Consume();
        }
        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
