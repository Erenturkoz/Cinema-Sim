using UnityEngine;
using UnityEngine.Rendering;

namespace Cinema.Game
{
    /// <summary>Presentation only. An accepted sale is already recorded before GiveBucket starts.</summary>
    [DefaultExecutionOrder(30)]
    public class PlayerArms : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Transform anchor;
        public bool HiddenForTicket { get; set; }
        private Hand hand;
        private PlayerArmsCamera cameras;
        private string action;
        private float actionUntil, contactAt;
        private int useFrame = -10;
        private string useClip;
        private GameObject gift;
        private HeldTool hiddenKit;
        public Animator Animator => animator;
        public string Playing { get; private set; } = "";
        private Cinema.Core.GameConfig Config => CinemaGame.Instance.Config;

        private void Awake()
        {
            hand = GetComponent<Hand>();
            cameras = GetComponent<PlayerArmsCamera>();
        }
        private void OnEnable()
        {
            cameras = GetComponent<PlayerArmsCamera>();
            RenderPipelineManager.beginCameraRendering += BeforeCamera;
            RenderPipelineManager.endCameraRendering += AfterCamera;
        }
        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            RenderPipelineManager.endCameraRendering -= AfterCamera;
            RestoreKit();
            CancelAction();
            SetCameraVisibility(true);
        }
        private void BeforeCamera(ScriptableRenderContext context, Camera camera) =>
            SetCameraVisibility(cameras != null && camera == cameras.ArmsCamera);
        private void AfterCamera(ScriptableRenderContext context, Camera camera) => SetCameraVisibility(false);
        private void SetCameraVisibility(bool visible)
        {
            if (animator == null) return;
            foreach (var renderer in animator.GetComponentsInChildren<Renderer>(true)) renderer.forceRenderingOff = !visible || HiddenForTicket;
        }
        public void UseLook(string clip) { useFrame = Time.frameCount; useClip = clip; }
        public void Interact()
        {
            if (hand.Held != ToolType.None || action == "GiveBucket") return;
            action = "Interact";
            actionUntil = Time.time + Config.ArmsInteractSeconds;
        }
        public void Give(Bucket bucket)
        {
            CancelAction();
            var visual = bucket.transform.Find("Visual");
            if (visual != null)
            {
                gift = new GameObject("SoldBucketVisual");
                gift.transform.SetParent(anchor, false);
                gift.transform.localPosition = bucket.transform.localPosition;
                gift.transform.localRotation = bucket.transform.localRotation;
                Instantiate(visual.gameObject, gift.transform, false);
                foreach (var t in gift.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = GameLayers.PlayerArmsIndex;
            }
            action = "GiveBucket";
            actionUntil = Time.time + Config.ArmsGiveSeconds;
            contactAt = Time.time + Config.ArmsGiveContactSeconds;
        }
        public void CancelAction()
        {
            if (gift != null) { gift.SetActive(false); Destroy(gift); }
            gift = null;
            action = null;
            actionUntil = 0;
        }
        private void RestoreKit()
        {
            if (hiddenKit != null) hiddenKit.SetVisualVisible(true);
            hiddenKit = null;
        }
        private void Update()
        {
            if (animator == null || CinemaGame.Instance == null) return;
            if (action != null && Time.time >= actionUntil) CancelAction();
            if (gift != null && Time.time >= contactAt) { gift.SetActive(false); Destroy(gift); gift = null; }
            var panel = FilmSession.Instance != null ? FilmSession.Instance.Problems.Panel : null;
            bool repair = panel != null && panel.IsOpen && hand.Held == ToolType.RepairKit;
            if (hiddenKit != null && (!repair || hiddenKit != hand.Current)) RestoreKit();
            if (repair && hiddenKit == null) { hiddenKit = hand.Current; hiddenKit.SetVisualVisible(false); }
            string clip = repair ? "Repair" : Time.time < actionUntil ? action :
                useFrame >= Time.frameCount - 1 && hand.UsePressed && !CinemaGame.Instance.InputLocked ? useClip :
                hand.Held == ToolType.None ? "Empty" : "Hold" + hand.Held;
            if (clip == Playing) return;
            Playing = clip;
            animator.CrossFadeInFixedTime(Animator.StringToHash(clip), Config.ArmsBlendSeconds);
        }
    }
}
