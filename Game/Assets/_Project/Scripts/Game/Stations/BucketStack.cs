using UnityEngine;

namespace Cinema.Game
{
    public class BucketStack : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject bucketPrefab;
        public string PromptKey(Interactor who) => who.Hand.Held == ToolType.None ? "prompt.take_bucket" : "prompt.hands_full";
        public void Interact(Interactor who)
        {
            if (who.Hand.Held != ToolType.None) return;
            var bucket = Instantiate(bucketPrefab, transform.position, transform.rotation, null);
            if (!who.Hand.TryTake(bucket.GetComponent<HeldTool>())) Destroy(bucket);
        }
        public string AltPromptKey(Interactor who) => "";
        public void AltInteract(Interactor who) { }
    }
}
