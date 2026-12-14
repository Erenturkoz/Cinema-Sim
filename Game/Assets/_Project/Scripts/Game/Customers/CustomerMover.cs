using Cinema.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Cinema.Game
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class CustomerMover : MonoBehaviour
    {
        private const float ArrivalRadius = .22f;
        private NavMeshAgent agent;
        private GameConfig config;
        private Vector3 target;
        private Vector3 progressAnchor;
        private float lastProgress;
        private bool moving;

        public bool Repathed { get; private set; }
        public bool Arrived => moving && Vector3.Distance(transform.position, target) <= ArrivalRadius;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            config = CinemaGame.Instance.Config;
            agent.speed = config.CustomerWalkSpeed;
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
            if (!moving || Time.deltaTime <= 0) return;
            // Net displacement ignores jitter and works before the full path distance is known.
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
            transform.SetPositionAndRotation(seat.SitPoint.position, seat.SitPoint.rotation);
        }

        internal void Stand(Seat seat)
        {
            transform.position = seat.StandPoint.position;
            agent.enabled = true;
        }
    }
}
