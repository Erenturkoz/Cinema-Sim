using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    [RequireComponent(typeof(Customer))]
    public class Sneaker : MonoBehaviour
    {
        private Customer customer;
        private GameConfig config;
        private Animator animator;
        private Transform head;
        private Arm left, right;
        private float hideUntil, blend;

        public bool HidesFace => customer.IsSneaker && customer.State == CustomerState.Seated && Time.time < hideUntil;

        private void Awake()
        {
            customer = GetComponent<Customer>();
            config = CinemaGame.Instance.Config;
            animator = GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman) return;
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            left = new Arm(animator, HumanBodyBones.LeftHand, -1);
            right = new Arm(animator, HumanBodyBones.RightHand, 1);
            // The beam needs the animated head position even outside the camera frustum.
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        public bool SellTicketAtDoor()
        {
            if (!customer.AcceptDoorTicket()) return false;
            if (head != null) animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            enabled = false;
            Destroy(this);
            return true;
        }

        private void LateUpdate()
        {
            if (CinemaGame.Instance.Paused) return;
            Vector3 target = head != null ? head.position : GetComponent<CapsuleCollider>().bounds.center;
            if (customer.State == CustomerState.Seated && Illuminated(target)) hideUntil = Time.time + config.SneakerHideSeconds;
            blend = Mathf.MoveTowards(blend, HidesFace ? 1 : 0, Time.deltaTime / config.SneakerBlendSeconds);
            if (head == null || blend <= 0) return;
            left.Cover(transform, target, blend);
            right.Cover(transform, target, blend);
        }

        private bool Illuminated(Vector3 target)
        {
            foreach (var tool in HeldTool.All)
            {
                var beam = tool.Beam;
                if (beam == null || !beam.isActiveAndEnabled) continue;
                Vector3 origin = beam.transform.position;
                Vector3 delta = target - origin;
                if (delta.sqrMagnitude > config.FlashlightMeters * config.FlashlightMeters ||
                    Vector3.Angle(beam.transform.forward, delta) > config.FlashlightHalfAngle) continue;
                int mask = ~(1 << GameLayers.PlayerIndex);
                return !Physics.Linecast(origin, target, out var hit, mask, QueryTriggerInteraction.Ignore)
                    || hit.collider.transform.IsChildOf(transform);
            }
            return false;
        }

        // Solve each elbow on the circle defined by the two bone lengths. The wrist
        // sits below the eyes, with the fingers pointing up and the elbow down and out.
        private sealed class Arm
        {
            private readonly Transform shoulder, elbow, wrist;
            private readonly int side;

            public Arm(Animator rig, HumanBodyBones hand, int side)
            {
                wrist = rig.GetBoneTransform(hand);
                elbow = wrist.parent;
                shoulder = elbow.parent;
                this.side = side;
            }

            public void Cover(Transform body, Vector3 face, float weight)
            {
                Vector3 outward = body.right * side;
                Vector3 goal = face + body.forward * .16f + outward * .065f + body.up * .035f;
                Vector3 reach = goal - shoulder.position;
                float upper = Vector3.Distance(shoulder.position, elbow.position);
                float lower = Vector3.Distance(elbow.position, wrist.position);
                float distance = Mathf.Clamp(reach.magnitude, Mathf.Abs(upper - lower) + .0001f, upper + lower);
                float along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
                Vector3 bend = Vector3.ProjectOnPlane(outward - body.up, reach).normalized;
                Vector3 joint = shoulder.position + reach.normalized * along +
                    bend * Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
                Aim(shoulder, elbow.position - shoulder.position, joint - shoulder.position, weight);
                Aim(elbow, wrist.position - elbow.position, goal - elbow.position, weight);
                Aim(wrist, wrist.up, body.up - outward * .2f, weight);
            }

            private static void Aim(Transform bone, Vector3 from, Vector3 to, float weight)
            {
                var turn = Quaternion.FromToRotation(from, to);
                bone.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * bone.rotation;
            }
        }
    }
}
