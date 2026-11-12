
using System;
using UnityEngine;
using UnityEngine.AI;

namespace LuckyNumber
{
    [RequireComponent(typeof(GhostAI))]
    [RequireComponent(typeof(NavMeshAgent))]
    public class GhostDoorOpener : MonoBehaviour
    {
        [Serializable]
        public class DoorEntry
        {
            public DoorInteractable door;
            public Transform doorwayCenter;
        }

        [Header("Doors")]
        [SerializeField] private DoorEntry[] doors;

        [Header("Detection")]
        [SerializeField] private float openDistance = 2.8f;
        [SerializeField] private float assaultOpenDistance = 4.5f;
        [SerializeField] private float pathTolerance = 1.25f;
        [SerializeField] private float checkInterval = 0.1f;

        private GhostAI _ghost;
        private NavMeshAgent _agent;
        private float _nextCheck;

        private void Awake()
        {
            _ghost = GetComponent<GhostAI>();
            _agent = GetComponent<NavMeshAgent>();
        }

        private void Update()
        {
            if (Time.time < _nextCheck)
                return;

            _nextCheck = Time.time + checkInterval;

            if (!CanOpenDoors())
                return;

            float distanceLimit =
                _ghost.State == GhostState.Assault
                    ? assaultOpenDistance
                    : openDistance;

            foreach (DoorEntry entry in doors)
            {
                if (entry == null ||
                    entry.door == null ||
                    entry.doorwayCenter == null)
                    continue;

                if (entry.door.IsOpen)
                    continue;

                Vector3 doorPosition =
                    entry.doorwayCenter.position;

                float distance =
                    HorizontalDistance(
                        transform.position,
                        doorPosition);

                if (distance > distanceLimit)
                    continue;

                if (!IsDoorOnPath(doorPosition))
                    continue;

                entry.door.Toggle();

                Debug.Log(
                    $"[GHOST DOOR] Opened {entry.door.name}");
            }
        }

        private bool CanOpenDoors()
        {
            if (_ghost == null || _agent == null)
                return false;

            RunState run = GameRunManager.Run;

            if (run == null ||
                (run.Phase != RunPhase.Haunting &&
                 run.Phase != RunPhase.Exorcism))
                return false;

            if (_ghost.State == GhostState.Dormant ||
                _ghost.State == GhostState.Banished)
                return false;

            if (!_agent.enabled ||
                !_agent.isOnNavMesh ||
                _agent.isStopped ||
                _agent.pathPending ||
                !_agent.hasPath)
                return false;

            return true;
        }

        private bool IsDoorOnPath(Vector3 doorPosition)
        {
            NavMeshPath path = _agent.path;

            if (path == null ||
                path.status == NavMeshPathStatus.PathInvalid)
                return false;

            Vector3[] corners = path.corners;

            if (corners == null || corners.Length < 2)
                return false;

            Vector3 previous = transform.position;

            for (int i = 1; i < corners.Length; i++)
            {
                Vector3 next = corners[i];

                float distance =
                    DistanceToSegmentXZ(
                        doorPosition,
                        previous,
                        next);

                if (distance <= pathTolerance)
                    return true;

                previous = next;
            }

            return false;
        }

        private static float HorizontalDistance(
            Vector3 a,
            Vector3 b)
        {
            Vector2 a2 = new Vector2(a.x, a.z);
            Vector2 b2 = new Vector2(b.x, b.z);

            return Vector2.Distance(a2, b2);
        }

        private static float DistanceToSegmentXZ(
            Vector3 point,
            Vector3 start,
            Vector3 end)
        {
            Vector2 p = new Vector2(point.x, point.z);
            Vector2 a = new Vector2(start.x, start.z);
            Vector2 b = new Vector2(end.x, end.z);

            Vector2 segment = b - a;

            float lengthSquared = segment.sqrMagnitude;

            if (lengthSquared < 0.0001f)
                return Vector2.Distance(p, a);

            float t = Mathf.Clamp01(
                Vector2.Dot(p - a, segment) /
                lengthSquared);

            Vector2 closest = a + segment * t;

            return Vector2.Distance(p, closest);
        }
    }
}
