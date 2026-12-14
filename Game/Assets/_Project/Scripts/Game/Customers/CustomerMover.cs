using Cinema.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Cinema.Game
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class CustomerMover : MonoBehaviour
    {
        private const float ArrivalRadius = .22f;
        private const float ProgressStep = .05f;
        private NavMeshAgent agent;
        private GameConfig config;
        private Vector3 target;
        private float bestRemaining;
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
            bestRemaining = float.PositiveInfinity;
            lastProgress = Time.time;
            Repathed = false;
            return agent.isOnNavMesh && agent.SetDestination(target);
        }

        private void Update()
        {
            if (!moving || Time.deltaTime <= 0) return;
            if (Arrived)
            {
                lastProgress = Time.time;
                bestRemaining = float.PositiveInfinity;
                Repathed = false;
                return;
            }

            // Path distance also decreases while walking around walls away from the goal.
            if (agent.isOnNavMesh && !agent.pathPending && agent.pathStatus == NavMeshPathStatus.PathComplete)
            {
                float remaining = agent.remainingDistance;
                // Receiving the initial path is not progress for a stationary agent.
                if (remaining > 0 && float.IsPositiveInfinity(bestRemaining))
                    bestRemaining = remaining;
                else if (remaining > 0 && remaining + ProgressStep < bestRemaining)
                {
                    bestRemaining = remaining;
                    lastProgress = Time.time;
                    Repathed = false;
                }
            }

            float stalled = Time.time - lastProgress;
            if (stalled >= config.CustomerWarpSeconds)
            {
                if (agent.Warp(target)) agent.SetDestination(target);
                lastProgress = Time.time;
                Repathed = false;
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
