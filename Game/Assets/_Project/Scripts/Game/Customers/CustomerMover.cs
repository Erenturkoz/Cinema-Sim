using Cinema.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Cinema.Game
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class CustomerMover : MonoBehaviour
    {
        private const float ArrivalRadius = .22f;
        private const int YieldPriority = 90;
        private int normalPriority;
        private NavMeshAgent agent;
        private GameConfig config;
        private Vector3 target;
        private Vector3 progressAnchor;
        private float lastProgress;
        private bool moving;
        private float holdUntil;
        private CustomerVisual look;

        public bool Repathed { get; private set; }
        public bool Arrived => moving && Vector3.Distance(transform.position, target) <= ArrivalRadius;

        internal bool Waiting => holdUntil > 0;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            config = CinemaGame.Instance.Config;
            agent.speed = config.CustomerWalkSpeed;
            normalPriority = agent.avoidancePriority;
            look = GetComponent<CustomerVisual>();
        }

        internal void SetSneaking(bool sneaking) =>
            agent.speed = config.CustomerWalkSpeed * (sneaking ? config.SneakerSpeedFactor : 1f);

        /// <summary>Stands still for the take animation, then leaves without making the next in line evade.</summary>
        internal void HoldVisual(float seconds)
        {
            agent.avoidancePriority = YieldPriority;
            Wait(seconds);
        }

        /// <summary>Keeps the destination but starts walking after the given seconds.</summary>
        internal void Wait(float seconds)
        {
            holdUntil = Time.time + seconds;
            if (agent.isOnNavMesh) agent.isStopped = true;
        }

        public bool MoveTo(Vector3 destination)
        {
            target = destination;
            moving = true;
            RecordProgress();
            return agent.isOnNavMesh && agent.SetDestination(target);
        }

        private void RecordProgress()
        {
            progressAnchor = transform.position;
            lastProgress = Time.time;
            Repathed = false;
        }

        private void Update()
        {
            if (holdUntil > 0 && Time.time >= holdUntil)
            {
                holdUntil = 0;
                if (agent.isOnNavMesh) agent.isStopped = false;
                RecordProgress();
            }
            if (!moving || Time.deltaTime <= 0 || holdUntil > 0) return;
            // Net displacement ignores jitter and works before the full path distance is known.
            if (Arrived) agent.avoidancePriority = normalPriority;
            if (Arrived || Vector3.Distance(transform.position, progressAnchor) >= config.CustomerProgressMeters)
            {
                RecordProgress();
                return;
            }

            float stalled = Time.time - lastProgress;
            if (stalled >= config.CustomerWarpSeconds)
            {
                if (agent.Warp(target)) agent.SetDestination(target);
                RecordProgress();
            }
            else if (!Repathed && stalled >= config.CustomerRepathSeconds)
            {
                if (agent.isOnNavMesh) agent.SetDestination(target);
                Repathed = true;
            }
        }

        internal void Sit(Seat seat)
        {
            moving = false;
            agent.enabled = false;
            // Retain the full capsule for aiming. StandPoint keeps walkers in the row's clear lane.
            Vector3 oldPosition = transform.position;
            Quaternion oldRotation = transform.rotation;
            if (look != null) look.VisualPose(out oldPosition, out oldRotation);
            transform.SetPositionAndRotation(seat.SitPoint.position, seat.SitPoint.rotation);
            if (look != null) look.BeginSit(oldPosition, oldRotation);
        }

        /// <summary>Leaves the seat. The walk to the exit waits holdSeconds so the stand-up animation can play; 0 waits for nothing.</summary>
        internal void Stand(Seat seat, float holdSeconds = 0)
        {
            Vector3 oldPosition = transform.position;
            Quaternion oldRotation = transform.rotation;
            if (look != null) look.VisualPose(out oldPosition, out oldRotation);
            transform.position = seat.StandPoint.position;
            agent.enabled = true;
            if (holdSeconds > 0 && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                holdUntil = Time.time + holdSeconds;
            }
            if (look != null) look.BeginStand(oldPosition, oldRotation, holdSeconds);
        }
    }
}
