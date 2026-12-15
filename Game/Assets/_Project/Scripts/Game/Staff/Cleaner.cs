using Cinema.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Cinema.Game
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class Cleaner : StaffMember
    {
        [SerializeField] private Transform mop;
        private NavMeshAgent agent;
        private ObstacleAvoidanceType avoidance;
        private NavMeshPath route, bestRoute;
        private Dirt target, deferred;
        private Vector3 home, progress;
        private float searchAt, retryAt, movedAt;
        private bool returning;
        private bool InHall => FilmSession.Instance.HallBounds.Contains(transform.position);

        protected override void Awake()
        {
            base.Awake();
            home = transform.position;
            agent = GetComponent<NavMeshAgent>();
            avoidance = agent.obstacleAvoidanceType;
            agent.speed = Game.Config.CustomerWalkSpeed;
            route = new NavMeshPath();
            bestRoute = new NavMeshPath();
        }

        private void Update()
        {
            if (Game.Paused || !agent.isOnNavMesh) return;
            bool open = FilmSession.Instance.Door.IsOpen;
            var phase = Game.Flow.Phase;
            bool onDuty = phase == DayPhase.BoxOffice || phase == DayPhase.Cleanup;

            if (!ReferenceEquals(target, null) && (!onDuty || target == null || !target.isActiveAndEnabled ||
                (!open && InHall != target.InHall))) Stop();

            if (target == null && onDuty && Time.time >= searchAt)
            {
                searchAt = Time.time + Game.Config.CleanerSearchInterval;
                FindWork(open);
            }

            if (target != null) ApproachAndClean();
            else if (returning)
            {
                if ((!open && InHall) || (!agent.pathPending && !agent.hasPath)) Stop();
                else if (Stalled())
                {
                    // In a single-file aisle let the crowd keep its path. Stay on the mesh
                    // and walk through the bottleneck without pushing anyone or warping.
                    agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
                    agent.SetDestination(home);
                    RecordProgress();
                }
            }
            else if ((open || !InHall) && Vector3.Distance(home, transform.position) > .2f)
            {
                returning = agent.SetDestination(home);
                RecordProgress();
            }

            Animate();
        }

        private void ApproachAndClean()
        {
            var offset = target.transform.position - transform.position;
            if (offset.magnitude > Game.Config.CleanerReach ||
                (agent.hasPath && agent.remainingDistance > Game.Config.CleanerReach))
            {
                if (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete || Stalled()) Defer();
                return;
            }

            if (!Working)
            {
                agent.ResetPath();
                Working = true;
                var direction = Vector3.ProjectOnPlane(offset, Vector3.up);
                if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(direction);
            }
            target.Clean(Time.deltaTime, Game.Config.CleanerSecondsPerDirt);
            if (target == null || !target.isActiveAndEnabled) Stop();
        }

        private void Defer()
        {
            deferred = target;
            retryAt = Time.time + Game.Config.CustomerRepathSeconds;
            Stop();
        }

        private void Animate()
        {
            float speed = agent.velocity.magnitude;
            if (Working) Pose("IdleCarry");
            else if (speed > .1f) Pose("Walk", speed / CustomerVisual.WalkClipSpeed);
            else Pose("Idle");
            if (mop != null)
            {
                mop.gameObject.SetActive(Working);
                if (Working) mop.localRotation = Quaternion.Euler(0, 22 * Mathf.Sin(Time.time * 5), 0);
            }
        }

        private void Stop()
        {
            target = null;
            agent.obstacleAvoidanceType = avoidance;
            returning = Working = false;
            agent.ResetPath();
            searchAt = 0;
        }

        private void FindWork(bool open)
        {
            float shortest = float.PositiveInfinity;
            foreach (var dirt in Dirt.All)
            {
                if (dirt == null || (!open && InHall != dirt.InHall) ||
                    (dirt == deferred && Time.time < retryAt)) continue;
                var spot = dirt.transform.position;
                if (!NavMesh.SamplePosition(spot, out var hit, Game.Config.CleanerReach, agent.areaMask) ||
                    !agent.CalculatePath(hit.position, route) || route.status != NavMeshPathStatus.PathComplete) continue;
                var corners = route.corners;
                float length = 0;
                for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
                if (length >= shortest) continue;
                shortest = length;
                (bestRoute, route) = (route, bestRoute);
                target = dirt;
            }
            if (target == null) return;
            returning = false;
            agent.obstacleAvoidanceType = avoidance;
            // A patch underfoot may produce an empty path. No movement is required.
            if (shortest <= Game.Config.CleanerReach &&
                Vector3.Distance(transform.position, target.transform.position) <= Game.Config.CleanerReach)
            {
                agent.ResetPath();
                return;
            }
            if (!agent.SetPath(bestRoute)) { Defer(); return; }
            RecordProgress();
        }

        private void RecordProgress()
        {
            progress = transform.position;
            movedAt = Time.time;
        }

        private bool Stalled()
        {
            if (Vector3.Distance(progress, transform.position) >= Game.Config.CustomerProgressMeters) RecordProgress();
            return Time.time - movedAt >= Game.Config.CustomerRepathSeconds;
        }
    }
}
