using System;
using System.Collections.Generic;
using System.Linq;
using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    /// <summary>
    /// Looks and animation of one customer. Reads Customer state and real movement speed, never changes a game rule.
    /// Clips are the Blender delivery: Idle, Walk, Sit, SitIdle, StandUp, Eat, Angry, PhoneSit (and Sneak).
    /// </summary>
    public class CustomerVisual : MonoBehaviour
    {
        public const float WalkClipSpeed = 0.99f;
        public const float StandingIconY = 1.95f;
        public const float SeatedIconY = 1.45f;
        private const float Fade = .15f;
        private const float SlideSeconds = .35f;
        private const float WalkStartSpeed = .25f;
        private const float WalkStopSpeed = .10f;
        private const float WarpSpeed = 4f;
        private static readonly Vector3 LapBucketPosition = new Vector3(0, .525f, -.05f);
        private static readonly Vector3 HandBucketPosition = new Vector3(0, -.05f, .08f);

        [SerializeField] private Animator animator;
        [SerializeField] private Transform visual;
        [SerializeField] private Transform icons;
        [SerializeField] private Transform bucket;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;
        [SerializeField] private SkinnedMeshRenderer body;
        [SerializeField] private SkinnedMeshRenderer[] bodies;
        [SerializeField] private Material[] looks;

        private enum Mode { Floor, SitSlide, Sitting, Seated, StandUp }

        private Customer customer;
        private PhoneTalk phone;
        private CapsuleCollider capsule;
        private System.Random rng;
        private readonly Dictionary<string, float> lengths = new Dictionary<string, float>();
        private readonly Dictionary<string, int> hashes = new Dictionary<string, int>();
        private Mode mode;
        private string playing = "";
        private Vector3 lastPosition;
        private float speed;
        private float modeEnds;
        private Vector3 slideFromPosition;
        private Quaternion slideFromRotation;
        private float slideStart, slideEnd;
        private bool sliding;
        private bool eating;
        private float mixUntil;
        private Vector3 capsuleCenter;
        private float capsuleHeight;
        private float takeStarted = -100, takeEnds, happyUntil, reactionUntil, nextLaugh, nextBlink, blinkStarted = -100;
        private string reaction;
        private bool wasBroken;
        private float wrongSeatUntil;
        public void ObjectToSeat() => wrongSeatUntil = Time.time + Config.CustomerReactionSeconds;
        private float lastMood;
        private static readonly string[] MainShapes = { "Happy", "Angry", "Sad", "Surprised", "Bored" };
        private Projector projector;
        [SerializeField] private Transform takenTicket;
        private GameConfig Config => CinemaGame.Instance.Config;
        public SkinnedMeshRenderer ActiveBody => body;

        /// <summary>The animation currently playing, for tests and debugging.</summary>
        public string Playing => playing;
        public Material Look => body != null ? body.sharedMaterial : null;
        public float StandUpSeconds => Length("StandUp");
        public Animator Animator => animator;
        public Transform Bucket => bucket;
        public int LookCount => looks != null ? looks.Length : 0;

        /// <summary>Where the body is drawn right now. A new slide starts here so nothing snaps when a slide is cut short.</summary>
        internal void VisualPose(out Vector3 position, out Quaternion rotation)
        {
            position = visual != null ? visual.position : transform.position;
            rotation = visual != null ? visual.rotation : transform.rotation;
        }

        /// <summary>Puts on look number index (editor screenshots and tests).</summary>
        public void SetLook(int index)
        {
            if (body != null && LookCount > 0) body.sharedMaterial = looks[Mathf.Abs(index) % LookCount];
        }

        private void Awake()
        {
            if (bodies == null || bodies.Length == 0) bodies = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (bodies.Length > 0) SelectBody(0);
            customer = GetComponent<Customer>();
            projector = UnityEngine.Object.FindFirstObjectByType<Projector>();
            phone = GetComponent<PhoneTalk>();
            capsule = GetComponent<CapsuleCollider>();
            capsuleCenter = capsule.center;
            capsuleHeight = capsule.height;
            lastPosition = transform.position;
            if (animator == null) return;
            animator.applyRootMotion = false;
            if (animator.runtimeAnimatorController != null)
                foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                    lengths[clip.name] = clip.length;
            if (bucket != null) bucket.gameObject.SetActive(false);
            if (takenTicket != null) takenTicket.gameObject.SetActive(false);
        }

        /// <summary>Called once at spawn with the game's seeded random so a run looks the same for the same seed.</summary>
        internal void Initialize(System.Random random)
        {
            rng = new System.Random(random.Next());
            if (bodies.Length > 0) SelectBody(rng.Next(bodies.Length));
            if (body != null && LookCount > 0) SetLook(body.name == "Customer_Elder" ? (rng.Next(2) == 0 ? 4 : 9) : rng.Next(LookCount));
            nextBlink = Time.time + RandomRange(Config.BlinkMinSeconds, Config.BlinkMaxSeconds);
            nextLaugh = Time.time + RandomRange(Config.CustomerLaughMinSeconds, Config.CustomerLaughMaxSeconds);
            lastMood = customer.Mood != null ? customer.Mood.Value : CinemaGame.Instance.Balance.StartMood;
            Play("Idle", true);
        }

        private float RandomRange(float min, float max) => min + (float)rng.NextDouble() * (max - min);

        public void SelectBody(int index)
        {
            if (bodies == null || bodies.Length == 0) return;
            body = bodies[Mathf.Abs(index) % bodies.Length];
            foreach (var skin in bodies) skin.gameObject.SetActive(skin == body);
        }

        internal void Take()
        {
            takeStarted = Time.time;
            takeEnds = Time.time + Config.CustomerTakeSeconds;
            happyUntil = takeEnds;
            GetComponent<CustomerMover>().HoldVisual(Config.CustomerTakeSeconds);
            Play("Take", true);
        }

        internal void React(string clip)
        {
            if (customer.HasPopcorn) return;
            reaction = clip;
            reactionUntil = Time.time + Config.CustomerReactionSeconds;
        }

        private float Length(string clip) => lengths.TryGetValue(clip, out float l) ? l : 1f;

        private void Start()
        {
            if (rng == null) rng = new System.Random(GetInstanceID());
        }

        // ---- called by CustomerMover when the root jumps between StandPoint and SitPoint ----------

        internal void BeginSit(Vector3 oldPosition, Quaternion oldRotation)
        {
            if (animator == null) return;
            mode = Mode.SitSlide;
            animator.speed = 1f;
            StartSlide(oldPosition, oldRotation, Time.time, Time.time + SlideSeconds);
            modeEnds = Time.time + SlideSeconds;
            capsule.center = new Vector3(0, .7f, -.15f);
            capsule.height = 1.3f;
            Play("Idle");
        }

        internal void BeginStand(Vector3 oldPosition, Quaternion oldRotation, float holdSeconds)
        {
            if (animator == null) return;
            capsule.center = capsuleCenter;
            capsule.height = capsuleHeight;
            SetBucketInHand();
            animator.speed = 1f;
            if (holdSeconds > 0)
            {
                mode = Mode.StandUp;
                modeEnds = Time.time + holdSeconds;
                StartSlide(oldPosition, oldRotation, modeEnds - SlideSeconds, modeEnds);
                Play("StandUp");
            }
            else
            {
                mode = Mode.Floor;
                StartSlide(oldPosition, oldRotation, Time.time, Time.time + SlideSeconds);
            }
        }

        private void StartSlide(Vector3 oldPosition, Quaternion oldRotation, float start, float end)
        {
            slideFromPosition = transform.InverseTransformPoint(oldPosition);
            slideFromRotation = Quaternion.Inverse(transform.rotation) * oldRotation;
            slideStart = start;
            slideEnd = end;
            sliding = true;
            ApplySlide();
        }

        private void ApplySlide()
        {
            if (!sliding) return;
            float t = Mathf.Clamp01((Time.time - slideStart) / Mathf.Max(.0001f, slideEnd - slideStart));
            float s = t * t * (3 - 2 * t);
            visual.localPosition = Vector3.Lerp(slideFromPosition, Vector3.zero, s);
            visual.localRotation = Quaternion.Slerp(slideFromRotation, Quaternion.identity, s);
            if (t >= 1) sliding = false;
        }

        // ---- per frame ---------------------------------------------------------------------------------

        private void Update()
        {
            if (animator == null || customer == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            float instant = (transform.position - lastPosition).magnitude / dt;
            lastPosition = transform.position;
            speed = instant > WarpSpeed ? 0 : Mathf.Lerp(speed, instant, 1 - Mathf.Exp(-10 * dt));
            ApplySlide();

            switch (mode)
            {
                case Mode.Floor: UpdateFloor(); break;
                case Mode.SitSlide:
                    if (Time.time >= modeEnds)
                    {
                        mode = Mode.Sitting;
                        modeEnds = Time.time + Length("Sit");
                        Play("Sit");
                    }
                    break;
                case Mode.Sitting:
                    if (Time.time >= modeEnds)
                    {
                        mode = Mode.Seated;
                        mixUntil = 0;
                        SetBucketInLap();
                    }
                    break;
                case Mode.Seated: UpdateSeated(); break;
                case Mode.StandUp:
                    if (Time.time >= modeEnds) mode = Mode.Floor;
                    break;
            }
            bool low = mode == Mode.Seated || mode == Mode.Sitting || mode == Mode.SitSlide;
            if (icons != null) icons.localPosition = new Vector3(0, low ? SeatedIconY : StandingIconY, 0);
            if (mode == Mode.Floor) UpdateBucket();
            UpdateFace();
        }

        private void UpdateFloor()
        {
            if (Time.time < takeEnds) { animator.speed = 1; Play("Take"); return; }
            // Different speeds to start and to stop walking, so a speed hovering near the limit does not flicker between clips.
            bool moving = playing == "Walk" || playing == "Sneak" || playing == "WalkCarry" || playing == "WalkAngry";
            bool walking = speed > (moving ? WalkStopSpeed : WalkStartSpeed);
            if (walking) Play(customer.IsSneaker && customer.State == CustomerState.GoingToSeat ? "Sneak" :
                customer.HasPopcorn ? "WalkCarry" : customer.State == CustomerState.Leaving && customer.Mood.Stars < Config.HappyStars ? "WalkAngry" : "Walk");
            else if (customer.HasPopcorn) Play("IdleCarry");
            else if (customer.IsAngry) Play("IdleImpatient");
            else Play("Idle");
            animator.speed = playing == "Sneak" ? speed / CinemaGame.Instance.Config.SneakClipSpeed :
                playing == "WalkAngry" ? speed / Config.CustomerAngryFootSpeed :
                playing == "Walk" || playing == "WalkCarry" ? Mathf.Clamp(speed / WalkClipSpeed, .4f, 3f) : 1f;
        }

        private void UpdateSeated()
        {
            animator.speed = 1f;
            bool broken = projector != null && projector.IsBroken;
            if (broken && !wasBroken) React("ScaredSit");
            wasBroken = broken;
            if (!customer.HasPopcorn && Time.time < reactionUntil && reaction == "ScaredSit") { Play(reaction); return; }
            if (phone != null && phone.IsTalking) { Play("PhoneSit"); return; }
            if (!customer.HasPopcorn)
            {
                if (Time.time < reactionUntil) { Play(reaction); return; }
                bool annoyed = Dirt.All.Any(d => Vector3.Distance(d.transform.position, transform.position) < Config.NearMeters) ||
                    CinemaGame.Instance.Spawner.Customers.Any(c => c != customer && c.GetComponent<PhoneTalk>().IsTalking &&
                        Vector3.Distance(c.transform.position, transform.position) < Config.NearMeters);
                if (annoyed) { Play("AnnoyedSit"); return; }
                if (CinemaGame.Instance.Flow.Phase == DayPhase.Film && Time.time >= nextLaugh)
                {
                    nextLaugh = Time.time + RandomRange(Config.CustomerLaughMinSeconds, Config.CustomerLaughMaxSeconds);
                    React("LaughSit"); Play("LaughSit"); return;
                }
                Play("SitIdle"); return;
            }
            // Eating is mixed with plain sitting so the hall never moves in step.
            if (Time.time >= mixUntil)
            {
                eating = !eating;
                mixUntil = Time.time + (eating ? Length("Eat") * (1 + rng.Next(3)) : 3f + (float)rng.NextDouble() * 6f);
            }
            Play(eating ? "Eat" : "SitIdle");
        }

        // The hand slot's axes do not point up, so the bucket in the hand is kept upright (hand position, body rotation).
        private void LateUpdate()
        {
            if (takenTicket != null) takenTicket.gameObject.SetActive(customer.HasTicket && Time.time < takeEnds &&
                Time.time >= takeStarted + Config.CustomerTakeContactSeconds && !customer.HasPopcorn);
            if (bucket != null && bucket.gameObject.activeSelf && (mode == Mode.Floor || mode == Mode.StandUp) && leftHand != null && rightHand != null)
            {
                bucket.position = (leftHand.position + rightHand.position) * .5f - Vector3.up * .13f;
                bucket.rotation = transform.rotation;
            }
        }

        private void UpdateBucket()
        {
            bool show = customer.HasPopcorn && Time.time >= takeStarted + Config.CustomerTakeContactSeconds;
            if (bucket != null && bucket.gameObject.activeSelf != show) SetBucketInHand();
        }

        private void SetBucketInHand()
        {
            if (bucket == null) return;
            bucket.gameObject.SetActive(customer.HasPopcorn && Time.time >= takeStarted + Config.CustomerTakeContactSeconds);
            bucket.SetParent(transform, false);
            bucket.localPosition = HandBucketPosition;
            bucket.localRotation = Quaternion.identity;
            bucket.localScale = Vector3.one * .75f;
        }

        private void SetBucketInLap()
        {
            if (bucket == null) return;
            bucket.gameObject.SetActive(customer.HasPopcorn);
            bucket.SetParent(transform, false);
            bucket.localPosition = LapBucketPosition;
            bucket.localRotation = Quaternion.identity;
            bucket.localScale = Vector3.one * .75f;
        }

        private void Play(string clip, bool force = false)
        {
            if (!force && playing == clip) return;
            if (!hashes.TryGetValue(clip, out int hash)) hashes[clip] = hash = Animator.StringToHash(clip);
            playing = clip;
            bool loops = clip != "Sit" && clip != "StandUp" && clip != "Take";
            bool reactionClip = clip == "LaughSit" || clip == "ClapSit" || clip == "ScaredSit";
            float offset = loops && !reactionClip && rng != null ? (float)rng.NextDouble() * Length(clip) : 0;
            if (force) animator.Play(hash, 0, loops && rng != null ? (float)rng.NextDouble() : 0);
            else animator.CrossFadeInFixedTime(hash, Fade, 0, offset);
        }

        private void UpdateFace()
        {
            if (body == null || body.sharedMesh == null || rng == null) return;
            if (customer.Mood.Value > lastMood) happyUntil = Time.time + Config.CustomerReactionSeconds;
            lastMood = customer.Mood.Value;
            string expression = Time.time < wrongSeatUntil ? "Angry" : playing == "ScaredSit" ? "Surprised" :
                playing == "IdleImpatient" ? "Bored" : customer.IsAngry || playing == "WalkAngry" ||
                (projector != null && projector.IsBroken && wasBroken && Time.time >= reactionUntil) ? "Angry" :
                playing == "AnnoyedSit" || (customer.State == CustomerState.WaitingDoor && CinemaGame.Instance.Flow.Elapsed > Config.BoxOfficeSeconds) ? "Bored" :
                customer.Mood.StrongestReason == MoodReason.NoPopcorn || customer.Mood.StrongestReason == MoodReason.EjectedUnfairly ? "Sad" :
                playing == "LaughSit" || playing == "ClapSit" || Time.time < happyUntil ? "Happy" : "";
            foreach (string shape in MainShapes)
            {
                int index = body.sharedMesh.GetBlendShapeIndex(shape);
                if (index >= 0) body.SetBlendShapeWeight(index, Mathf.MoveTowards(body.GetBlendShapeWeight(index),
                    shape == expression ? 100 : 0, 100 * Time.deltaTime / Config.FaceBlendSeconds));
            }
            if (Time.time >= nextBlink)
            {
                blinkStarted = Time.time;
                nextBlink = Time.time + RandomRange(Config.BlinkMinSeconds, Config.BlinkMaxSeconds);
            }
            float blink = (Time.time - blinkStarted) / Config.BlinkSeconds;
            SetShape("Blink", expression != "Bored" && blink < 1 ? Mathf.Sin(blink * Mathf.PI) * 100 : 0);
            SetShape("MouthOpen", playing == "Eat" || playing == "PhoneSit" ? (Mathf.Sin(Time.time * 8) + 1) * 30 : 0);
        }

        private void SetShape(string name, float weight)
        {
            int index = body.sharedMesh.GetBlendShapeIndex(name);
            if (index >= 0) body.SetBlendShapeWeight(index, weight);
        }
    }
}
