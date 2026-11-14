using System;
using UnityEngine;
using UnityEngine.AI;

namespace LuckyNumber
{
    public enum GhostState
    {
        Dormant,
        Patrol,
        Investigate,
        Stalk,
        Hunt,
        Search,
        Banished,
        Assault
    }
    [RequireComponent(typeof(NavMeshAgent))]
    public class GhostAI : MonoBehaviour
    {
        [Header("References")] 
        [SerializeField] private Transform player;
        [SerializeField] private Transform playerEye;
        [SerializeField] private PlayerHidingController playerHiding;
        [SerializeField] private GhostThreatManager threat;

        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Transform eyePoint;
        [SerializeField] private Transform altarTarget;

        [Header("Placed Locations")] 
        [SerializeField] private GhostRoom[] rooms;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private HidingSpot[] hidingSpots;

        [Header("Detection Settings")] 
        [SerializeField] private LayerMask visionMask = ~0;
        [SerializeField] private float fieldOfView = 90f;
        [SerializeField] private float captureDistance = 1.5f;
        [SerializeField] private float loseSightSeconds = 2f;

        [Header("Chase Tracking")]
        [Tooltip("FOV used while hunting. The ghost is locked on, so it is much wider than the patrol FOV.")]
        [SerializeField, Range(0f, 360f)] private float huntFieldOfView = 220f;
        [Tooltip("FOV used while searching / investigating (alert, but not locked on).")]
        [SerializeField, Range(0f, 360f)] private float alertFieldOfView = 140f;
        [Tooltip("Inside this distance the ghost notices the player in any direction (still needs line of sight).")]
        [SerializeField, Min(0f)] private float closeAwarenessRadius = 2.5f;
        [Tooltip("After line of sight breaks mid-chase, the ghost keeps tracking the player's real position this long " +
                 "(it 'heard which way you went'). Stops instantly if the player hides.")]
        [SerializeField, Min(0f)] private float chaseMemorySeconds = 1.5f;
        [Tooltip("When memory runs out, the ghost runs to where the player was heading, this many seconds ahead.")]
        [SerializeField, Min(0f)] private float predictionSeconds = 1.0f;
        [SerializeField, Min(0f)] private float maxPredictionDistance = 5f;

        [Header("Search Sweep")]
        [SerializeField, Min(1f)] private float searchSweepRadius = 6f;
        [SerializeField, Min(0f)] private float minSearchLookPause = 1.2f;
        [SerializeField, Min(0f)] private float maxSearchLookPause = 2.5f;

        [Header("Behaviour")] 
        [SerializeField] private float investigateWait = 4f;
        [SerializeField] private float stalkSweepTime = 4f;
        [SerializeField] private float destinationRefresh = 0.2f;

        [Header("Hiding Recovery")]
        [SerializeField] private float avoidCheckedRoomSeconds = 15f;

        [Header("Patrol Pacing")]
        [SerializeField, Min(0f)] private float minPatrolPause = 7f;
        [SerializeField, Min(0f)] private float maxPatrolPause = 12f;
        [SerializeField, Range(0f, 90f)] private float patrolLookAngle = 40f;
        [SerializeField, Min(0f)] private float patrolLookFrequency = 0.8f;

        [Header("Final Exorcism")] 
        [SerializeField] private FinalExorcismController exorcism;
        [SerializeField] private float assaultSpeed = 6.0f;
        
        [Header("Ghost Animation")]
        [SerializeField] private GhostAnimationController animationController;
        
        [Header("Player Flashlight")]
        [SerializeField] private PlayerFlashlight playerFlashlight;
        public bool IsAttacking =>
            animationController != null &&
            animationController.IsAttacking;
        
        private float _exorcismStunnedUntil;
        private float _nextAssaultUpdate;
        private bool _exorcismSpawnUsed;
        private float _devilSpeedBoostUntil;
        private float _devilSpeedMultiplier = 1f;

        
        private NavMeshAgent _agent;
        private GhostState _state = GhostState.Dormant;
        private bool _awake;

        private Vector3 _lastKnownPosition;
        private float _lastSeenTime;
        private float _forcedKnowledgeUntil;
        private float _nextDestinationUpdate;
        private float _nextPatrolChoice;
        private float _nextStalkTime;
        private float _waitUntil;
        private float _searchUntil;
        private float _banishUntil;

        private GhostRoom _lastNoisyRoom;
        private float _lastRoomNoiseTime;

        private HidingSpot _suspectedSpot;
        private float _suspectedTime;
        private HidingSpot _searchSpot;
        private bool _checkSearchSpot;
        private float _stalkStartedAt;
        
        private GhostRoom _recentlyCheckedRoom;
        private float _avoidCheckedRoomUntil;
        private bool _retreatingFromHidingSpot;

        private Vector3 _requestedDestination;
        private bool _hasRequestedDestination;
        private GhostRoom _currentPatrolRoom;
        private GhostRoom _previousPatrolRoom;
        private Vector3 _lastPatrolProgressPosition;
        private float _lastPatrolProgressTime;
        private float _patrolPauseStartedAt;
        private float _patrolPauseUntil;
        private Quaternion _patrolFacingAtArrival;
        // Chase tracking
        private Vector3 _prevPlayerPosition;
        private bool _hasPrevPlayerPosition;
        private Vector3 _playerVelocity;
        private Vector3 _lastKnownVelocity;
        private bool _headingToPrediction;

        // Search sweep
        private Vector3 _searchCenter;
        private float _searchPauseStartedAt;
        private float _searchPauseUntil;
        private Quaternion _searchFacing;

        private readonly RaycastHit[] _visionHits = new RaycastHit[16];

        private readonly System.Collections.Generic.Dictionary<GhostRoom, float> _lastVisited =
            new System.Collections.Generic.Dictionary<GhostRoom, float>();


        public GhostState State => _state;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
        }

        private void OnEnable()
        {
            GameEvents.PhaseChanged += OnPhaseChanged;
            GameEvents.RunGenerated += OnRunGenerated;
            GameEvents.NoiseEmitted += OnNoiseEmitted;
            GameEvents.WrathStarted += OnWrathStarted;
            GameEvents.InactivityCheckDue += OnInactivityCheck;
            GameEvents.FateResolved += OnFateResolved;
        }

        private void OnDisable()
        {
            GameEvents.PhaseChanged -= OnPhaseChanged;
            GameEvents.RunGenerated -= OnRunGenerated;
            GameEvents.NoiseEmitted -= OnNoiseEmitted;
            GameEvents.WrathStarted -= OnWrathStarted;
            GameEvents.InactivityCheckDue -= OnInactivityCheck;
            GameEvents.FateResolved -= OnFateResolved;
        }

        private void Start()
        {
            if (visualRoot != null)
            {
                visualRoot.SetActive(false);
            }

            if (_agent.isOnNavMesh)
            {
                _agent.isStopped = true;
            }

            if (GameRunManager.Run != null)
            {
                OnPhaseChanged(GameRunManager.Run.Phase);
            }
        }

        private void OnRunGenerated(RunState run)
        {
            _awake = false;
            _lastNoisyRoom = null;
            _suspectedSpot = null;
            _searchSpot = null;
            _forcedKnowledgeUntil = 0f;
            _recentlyCheckedRoom = null;
            _avoidCheckedRoomUntil = 0f;
            _retreatingFromHidingSpot = false;
            _currentPatrolRoom = null;
            _previousPatrolRoom = null;
            _hasRequestedDestination = false;
            _patrolPauseUntil = 0f;
            _exorcismStunnedUntil = 0f;
            _nextAssaultUpdate = 0f;
            _exorcismSpawnUsed = false;
            _devilSpeedBoostUntil = 0f;
            _devilSpeedMultiplier = 1f;

            SetState(GhostState.Dormant);
        }

        
        private void OnPhaseChanged(RunPhase phase)
        {
            switch (phase)
            {
                case RunPhase.Haunting:
                    if (!_awake)
                    {
                        Awaken();
                    }
                    else if (_state == GhostState.Assault)
                    {
                        // Aborted ritual: ghost resumes hunting.
                        EnterHunt(true);
                    }
                    break;

                case RunPhase.Exorcism:
                    if (!_awake)
                    {
                        Awaken();
                    }

                    if (_awake)
                    {
                        // Spawn far away only on the first
                        // exorcism attempt this run.
                        if (!_exorcismSpawnUsed)
                        {
                            WarpToFarthestSpawn();
                            _exorcismSpawnUsed = true;
                        }

                        _exorcismStunnedUntil = 0f;

                        SetState(GhostState.Assault);

                        if (altarTarget != null)
                        {
                            MoveTo(altarTarget.position);
                        }

                        _nextAssaultUpdate = 0f;

                        Debug.Log(
                            "[GHOST] ASSAULT: Moving to ritual altar.");
                    }
                    break;

                case RunPhase.CardSelect:
                case RunPhase.Generate:
                case RunPhase.Preparation:
                case RunPhase.Ending:
                    _awake = false;
                    SetState(GhostState.Dormant);
                    break;
            }
        }


        private void Awaken()
        {
            if(player == null || threat == null || !_agent.isOnNavMesh)
            {
                Debug.LogError(
                    "[GHOST] Missing references or ghost " +
                    "is not standing on a baked NavMesh.");
                return;
            }
            WarpToFarthestSpawn();
            _awake = true;
            _lastKnownPosition = player.position;
            _lastSeenTime = Time.time;
            _forcedKnowledgeUntil = 0f;
            
            EnterPatrol(true);
            Debug.Log("[GHOST] Awakened at 05:00");
        }

        private void SetState(GhostState next)
        {
            bool changed = _state != next;
            _state = next;

            if (next != GhostState.Patrol)
            {
                _retreatingFromHidingSpot = false;
                _patrolPauseUntil = 0f;
                if (_agent != null && _agent.isOnNavMesh)
                    _agent.updateRotation = true;
            }
            
            bool hidden = next == GhostState.Dormant ||
                          next == GhostState.Banished;
            
            if(visualRoot != null)
            {
                visualRoot.SetActive(!hidden);
            }

            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = hidden;
                if (hidden)
                {
                    _agent.ResetPath();
                    _hasRequestedDestination = false;
                }
            }

            if (!changed)
            {
                return;
            }
            GameEvents.RaiseGhostStateChanged(next);
            Debug.Log($"[GHOST] State -> {next}");

        }

        private void Update()
        {
            if (!_awake || player == null || threat == null || !_agent.isOnNavMesh)
            {
                return;
            }
            
            if (IsAttacking)
                return;
            
            if (_state == GhostState.Banished)
            {
                if (Time.time >= _banishUntil)
                {
                    WarpToFarthestSpawn();
                    EnterPatrol(true);
                }
                return;
            }
            
            if (_state == GhostState.Assault)
            {
                _agent.speed = assaultSpeed;
            }
            else if (_state == GhostState.Hunt)
            {
                _agent.speed = threat.EffectiveChaseSpeed;
            }
            else
            {
                _agent.speed = threat.PatrolSpeed;
            }
            
            if (Time.time < _devilSpeedBoostUntil)
            {
                _agent.speed *= _devilSpeedMultiplier;
            }
            
            TrackPlayerVelocity();

            bool seesPlayer = CanSeePlayer();

            if (seesPlayer)
            {
                _lastKnownPosition = player.position;
                _lastKnownVelocity = _playerVelocity;
                _lastSeenTime = Time.time;
                _headingToPrediction = false;
                
                RememberNearbyHidingSpot(player.position);
                
                if(_state!= GhostState.Hunt && _state != GhostState.Assault)
                {
                    EnterHunt(false);
                }
            }

            switch (_state)
            {
                case GhostState.Patrol:
                    UpdatePatrol();
                    break;
                case GhostState.Investigate:
                    UpdateInvestigate();
                    break;
                case GhostState.Stalk:
                    UpdateStalk();
                    break;
                case GhostState.Hunt:
                    UpdateHunt(seesPlayer);
                    break;
                case GhostState.Search:
                    UpdateSearch();
                    break;
                case GhostState.Assault:
                    UpdateAssault(seesPlayer);
                    break;
            }
        }
        private void TrackPlayerVelocity()
        {
            float dt = Time.deltaTime;
            bool hidden = playerHiding != null && playerHiding.IsHidden;

            if (hidden || dt <= 0f)
            {
                // Hiding teleports the player into the spot; don't
                // turn that jump into a fake velocity.
                _hasPrevPlayerPosition = false;
                _playerVelocity = Vector3.zero;
                return;
            }

            Vector3 current = player.position;
            if (_hasPrevPlayerPosition)
            {
                Vector3 delta = current - _prevPlayerPosition;
                delta.y = 0f;
                Vector3 raw = delta / dt;
                if (raw.sqrMagnitude > 400f) raw = Vector3.zero; // teleport / warp
                _playerVelocity = Vector3.Lerp(
                    _playerVelocity, raw, 1f - Mathf.Exp(-10f * dt));
            }

            _prevPlayerPosition = current;
            _hasPrevPlayerPosition = true;
        }

        private Vector3 PredictPlayerPosition(Vector3 from, Vector3 velocity)
        {
            Vector3 offset = Vector3.ClampMagnitude(
                velocity * predictionSeconds, maxPredictionDistance);
            Vector3 predicted = from + offset;

            if (!NavMesh.SamplePosition(from, out NavMeshHit start, 2f, _agent.areaMask))
                return from;

            // Stop the prediction at walls / NavMesh edges.
            if (NavMesh.Raycast(start.position, predicted, out NavMeshHit edge, _agent.areaMask))
                return edge.position;

            return predicted;
        }

        //Patrol
        private void EnterPatrol(bool resetStalkClock)
        {
            SetState(GhostState.Patrol);
            _retreatingFromHidingSpot = false;
            _patrolPauseUntil = 0f;
            ResetPatrolProgress();

            if (resetStalkClock)
            {
                _nextStalkTime = Time.time + threat.HuntInterval;
            }
            ChoosePatrolDestination();
        }

       private void ChoosePatrolDestination()
        {
    if (rooms == null || rooms.Length == 0 || !_agent.isOnNavMesh)
        return;

    for (int pass = 0; pass < 2; pass++)
    {
        float totalWeight = 0f;
        NavMeshPath path = new NavMeshPath();

        foreach (GhostRoom room in rooms)
        {
            if (!EligiblePatrolRoom(room, pass, path))
                continue;
            totalWeight += RoomWeight(room);
        }

        if (totalWeight <= 0f)
            continue;

        float roll = UnityEngine.Random.Range(0f, totalWeight);
        GhostRoom selected = null;

        foreach (GhostRoom room in rooms)
        {
            if (!EligiblePatrolRoom(room, pass, path))
                continue;

            selected = room;
            roll -= RoomWeight(room);
            if (roll <= 0f)
                break;
        }

        if (selected == null)
            continue;

        // Pass 1 may pick the room we're already standing in.
        // That is not a real destination, so don't loop on it.
        if (selected == _currentPatrolRoom &&
            Vector3.Distance(transform.position, selected.patrolPosition) < 2.5f)
            continue;

        if (!MoveTo(selected.patrolPosition))
            continue;

        _previousPatrolRoom = _currentPatrolRoom;
        _currentPatrolRoom = selected;
        _lastVisited[selected] = Time.time;
        _patrolPauseUntil = 0f;
        _nextPatrolChoice = Time.time + 2f;
        ResetPatrolProgress();

        Debug.Log($"[GHOST] Patrol destination -> {selected.name}");
        return;
    }

    // Nothing reachable: wander locally so the ghost never freezes,
    // and clear the stale destination so the retry logic can run.
    _hasRequestedDestination = false;
    _nextPatrolChoice = Time.time + 3f;

    if (!TryWanderNearby())
    {
        _agent.isStopped = false;
        Debug.LogWarning(
            "[GHOST] Cannot find a reachable patrol point. " +
            "Check GhostRooms, patrol positions and NavMesh connections (doorways).");
    }
}

private bool TryWanderNearby()
{
    for (int i = 0; i < 8; i++)
    {
        Vector3 random = transform.position +
                         UnityEngine.Random.insideUnitSphere * 8f;
        random.y = transform.position.y;

        if (!NavMesh.SamplePosition(random, out NavMeshHit hit, 3f, _agent.areaMask))
            continue;

        if ((hit.position - transform.position).sqrMagnitude < 4f)
            continue;

        if (!MoveTo(hit.position))
            continue;

        _patrolPauseUntil = 0f;
        _nextPatrolChoice = Time.time + 2f;
        ResetPatrolProgress();
        Debug.LogWarning(
            "[GHOST] No reachable patrol room; wandering nearby. " +
            "The NavMesh is probably broken at a doorway.");
        return true;
    }
    return false;
} 

        private bool EligiblePatrolRoom(GhostRoom room, int pass, NavMeshPath path)
        {
            if (room == null || RoomWeight(room) <= 0f)
                return false;

            if (pass == 0 && room == _currentPatrolRoom)
                return false;

            if (!NavMesh.SamplePosition(
                    room.patrolPosition, out NavMeshHit hit,
                    2f, _agent.areaMask))
                return false;

            // A sampled position can be on another NavMesh island.
            // Only choose points with a complete path from this ghost.
            return NavMesh.CalculatePath(
                       transform.position, hit.position,
                       _agent.areaMask, path) &&
                   path.status == NavMeshPathStatus.PathComplete;
        }
        
        public void StunFromExorcism(float duration)
        {
            if (!_awake || _state != GhostState.Assault)
                return;

            _exorcismStunnedUntil = Mathf.Max(
                _exorcismStunnedUntil,
                Time.time + Mathf.Max(0f, duration));

            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
            }

            Debug.Log(
                $"[GHOST] Stunned by ritual for {duration:0.0}s");
        }


        private float RoomWeight(GhostRoom room)
        {
            // Temporarily avoid the room containing the just-checked wardrobe.
            // Only exclude it if there is at least one other assigned room.
            if (room == _recentlyCheckedRoom &&
                Time.time < _avoidCheckedRoomUntil &&
                rooms != null)
            {
                foreach (GhostRoom other in rooms)
                {
                    if (other != null && other != room)
                        return 0f;
                }
            }

            float weight = room == _lastNoisyRoom &&
                           Time.time - _lastRoomNoiseTime < 15f ? 3f : 1f;

            // Discourage immediate backtracking without forbidding it.
            if (room == _previousPatrolRoom)
                weight *= 0.45f;
            float lastVisit = _lastVisited.TryGetValue(room, out float t) ? t : -999f;
            weight *= Mathf.Lerp(1f, 3f, Mathf.Clamp01((Time.time - lastVisit) / 90f));
            return weight;
        }

        private void BeginPatrolPause()
        {
            float minimum = Mathf.Min(minPatrolPause, maxPatrolPause);
            float maximum = Mathf.Max(minPatrolPause, maxPatrolPause);
            float seconds = UnityEngine.Random.Range(minimum, maximum);

            if (seconds <= 0f)
            {
                ChoosePatrolDestination();
                return;
            }

            _patrolPauseStartedAt = Time.time;
            _patrolPauseUntil = Time.time + seconds;
            _patrolFacingAtArrival = transform.rotation;
            _agent.isStopped = true;
            _agent.updateRotation = false;

            string roomName = _currentPatrolRoom != null
                ? _currentPatrolRoom.name : "waypoint";
            Debug.Log($"[GHOST] Watching {roomName} for {seconds:0.0}s");
        }

        private void LookAroundWhilePaused()
        {
            float elapsed = Time.time - _patrolPauseStartedAt;
            float yaw = Mathf.Sin(elapsed * patrolLookFrequency) * patrolLookAngle;
            Quaternion target = _patrolFacingAtArrival * Quaternion.Euler(0f, yaw, 0f);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, target, 55f * Time.deltaTime);
        }

        private void UpdatePatrol()
        {
            // After searching a wardrobe, let the ghost actually reach
            // the retreat room before resuming normal patrol selection.
            if (_retreatingFromHidingSpot)
            {
                if (ReachedDestination())
                {
                    _retreatingFromHidingSpot = false;
                    ResetPatrolProgress();
                    Debug.Log("[GHOST] Finished retreat. Pausing before patrol.");
                    BeginPatrolPause();
                }
                else if (!_agent.pathPending && !_agent.hasPath)
                {
                    _retreatingFromHidingSpot = false;
                    _nextPatrolChoice = Time.time + 1f;
                    ResetPatrolProgress();
                    Debug.LogWarning("[GHOST] Retreat path lost; retrying patrol.");
                }
                else if (HasStoppedMakingProgress())
                {
                    _retreatingFromHidingSpot = false;
                    _nextPatrolChoice = Time.time + 1f;
                    ResetPatrolProgress();
                    Debug.LogWarning("[GHOST] Retreat obstructed; retrying patrol.");
                }
                return;
            }

            if (Time.time >= _nextStalkTime)
            {
                EnterStalk();
                return;
            }

            // At a waypoint, remain for a few seconds and scan the room.
            // Vision and hearing still interrupt this pause normally.
            if (_patrolPauseUntil > 0f)
            {
                if (Time.time < _patrolPauseUntil)
                {
                    LookAroundWhilePaused();
                    return;
                }

                _patrolPauseUntil = 0f;
                _agent.updateRotation = true;
                ChoosePatrolDestination();
                return;
            }

            if (Time.time < _nextPatrolChoice)
                return;

            // Arriving does not mean immediately running to another room.
            if (ReachedDestination())
            {
                BeginPatrolPause();
                return;
            }

            // Recover from a failed path or door/obstacle obstruction.
            if ((!_agent.pathPending && !_agent.hasPath) ||
                HasStoppedMakingProgress())
            {
                Debug.LogWarning("[GHOST] Patrol path stalled; choosing another room.");
                ChoosePatrolDestination();
            }
        }

        private void ResetPatrolProgress()
        {
            _lastPatrolProgressPosition = transform.position;
            _lastPatrolProgressTime = Time.time;
        }

        private bool HasStoppedMakingProgress()
        {
            if (Vector3.Distance(
                    transform.position,
                    _lastPatrolProgressPosition) >= 0.35f)
            {
                ResetPatrolProgress();
                return false;
            }

            // Don't treat planned arrival/waiting as a navigation failure.
            return !ReachedDestination() &&
                   Time.time - _lastPatrolProgressTime > 4f;
        }

        //Investigate
        private void EnterInvestigate(Vector3 position)
        {
            SetState(GhostState.Investigate);
            _waitUntil = 0f;
            MoveTo(position);
        }

        private void UpdateInvestigate()
        {
            if(!ReachedDestination())
            {
                return;
            }

            if (_waitUntil == 0f)
            {
                _waitUntil = Time.time + investigateWait;
            }

            if (Time.time >= _waitUntil)
            {
                EnterPatrol(false);
            }
        }
        //Stalk

        private void EnterStalk()
        {
            SetState(GhostState.Stalk);
            _waitUntil = 0f;
            _stalkStartedAt = Time.time;

            GhostRoom playerRoom = FindRoom(player.position);
            if (playerRoom != null)
            {
                MoveTo(playerRoom.patrolPosition);
            }
            else
            {
                MoveTo(player.position);
            }
        }
        
        private void UpdateStalk()
        {
           if(!ReachedDestination())
           {
               if (Time.time - _stalkStartedAt > 25f)
               {
                   EnterPatrol(true);
                   return;
               }
           }
           if (_waitUntil == 0)
           {
               _waitUntil = Time.time + stalkSweepTime;
           }

           if (Time.time >= _waitUntil)
           {
               EnterPatrol(true);
           }
        }
        
        //Hunt

        private void EnterHunt(bool forced)
        {
            SetState(GhostState.Hunt);
            
            _lastKnownPosition = player.position;
            _lastSeenTime = Time.time;

            _forcedKnowledgeUntil = forced ? Time.time + 3f : 0f;
            _lastKnownVelocity = _playerVelocity;
            _headingToPrediction = false;

            _nextDestinationUpdate = 0f;
            MoveTo(_lastKnownPosition);
        }

        private void UpdateHunt(bool seesPlayer)
        {
            float distance = Vector3.Distance(transform.position, player.position);

            if(seesPlayer && distance <= captureDistance)
            {
                CapturePlayer();
                return;
            }

            bool forcedKnowledge = Time.time < _forcedKnowledgeUntil;
            bool playerHidden = playerHiding != null && playerHiding.IsHidden;

            // Short chase memory: a quick sidestep or ducking round a
            // corner doesn't instantly throw the ghost off. Hiding does.
            bool chaseMemory = !playerHidden &&
                               Time.time - _lastSeenTime <= chaseMemorySeconds;

            if (seesPlayer || forcedKnowledge || chaseMemory)
            {
                if (!seesPlayer && !playerHidden)
                {
                    _lastKnownPosition = player.position;
                    _lastKnownVelocity = _playerVelocity;
                    RememberNearbyHidingSpot(player.position);
                }

                if (Time.time >= _nextDestinationUpdate)
                {
                    MoveTo(player.position);
                    _nextDestinationUpdate = Time.time + destinationRefresh;
                }
                return;
            }

            // Memory ran out: commit to where the player was heading.
            if (!_headingToPrediction)
            {
                _headingToPrediction = true;
                Vector3 predicted = PredictPlayerPosition(
                    _lastKnownPosition, _lastKnownVelocity);
                if (!MoveTo(predicted))
                    MoveTo(_lastKnownPosition);
                _nextDestinationUpdate = Time.time + destinationRefresh;
            }
            if (threat.IsWrathActive)
            {
                if (ReachedDestination() &&
                    Time.time >= _nextDestinationUpdate)
                {
                    GhostRoom room = FindRoom(_lastKnownPosition);

                    if (room != null)
                        MoveTo(room.patrolPosition);

                    _nextDestinationUpdate = Time.time + 1.5f;
                }

                return;
            }
            float lastKnowledge = Mathf.Max(
                _lastSeenTime + chaseMemorySeconds, _forcedKnowledgeUntil);
            if (Time.time - lastKnowledge >= loseSightSeconds ||
                ReachedDestination())
            {
                EnterSearch();
            }
        }
        
        //Search & Hide

        private void EnterSearch()
        {
            SetState(GhostState.Search);
            _searchUntil = Time.time + threat.SearchDuration;
            _checkSearchSpot = false;
            _searchSpot = null;

            if (playerHiding != null && playerHiding.IsHidden && playerHiding.CurrentSpot == _suspectedSpot &&
                Time.time - _suspectedTime <= 5f)
            {
                _searchSpot = _suspectedSpot;
            }

            _searchPauseUntil = 0f;
            _searchCenter = PredictPlayerPosition(
                _lastKnownPosition, _lastKnownVelocity);
            ResetPatrolProgress();

            if (_searchSpot != null && _searchSpot.ExitPoint != null)
            {
                MoveTo(_searchSpot.ExitPoint.position);
            }
            else if (!MoveTo(_searchCenter))
            {
                _searchCenter = _lastKnownPosition;
                MoveTo(_lastKnownPosition);
            }
        }

        private void UpdateSearch()
        {
            if (Time.time >= _searchUntil)
            {
                EnterPatrol(true);
                return;
            }

            if (_searchSpot == null)
            {
                UpdateSearchSweep();
                return;
            }

            if (_checkSearchSpot ||
                !ReachedDestination())
            {
                return;
            }

            _checkSearchSpot = true;

            bool playerInside =
                playerHiding != null &&
                playerHiding.IsHidden &&
                playerHiding.CurrentSpot == _searchSpot;

            if (playerInside &&
                UnityEngine.Random.value < threat.HidingCheckChance)
            {
                Debug.Log("[GHOST] Found player hiding!");
                CapturePlayer();
                return;
            }

            Debug.Log("[GHOST] Checked hiding spot. Nothing found; leaving area.");
            RetreatFromCheckedHidingSpot();
        }

        // No wardrobe to check: sweep around where the player was
        // heading instead of standing frozen on the last-seen spot.
        private void UpdateSearchSweep()
        {
            if (_searchPauseUntil > 0f)
            {
                if (Time.time < _searchPauseUntil)
                {
                    float elapsed = Time.time - _searchPauseStartedAt;
                    float yaw = Mathf.Sin(elapsed * 2.2f) * 75f;
                    Quaternion target = _searchFacing * Quaternion.Euler(0f, yaw, 0f);
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation, target, 160f * Time.deltaTime);
                    return;
                }

                _searchPauseUntil = 0f;
                MoveToNextSearchPoint();
                return;
            }

            bool arrived = ReachedDestination();
            bool stalled = (!_agent.pathPending && !_agent.hasPath) ||
                           HasStoppedMakingProgress();

            if (!arrived && !stalled)
                return;

            float minimum = Mathf.Min(minSearchLookPause, maxSearchLookPause);
            float maximum = Mathf.Max(minSearchLookPause, maxSearchLookPause);
            _searchPauseStartedAt = Time.time;
            _searchPauseUntil = Time.time + Mathf.Max(0.05f, UnityEngine.Random.Range(minimum, maximum));
            _searchFacing = transform.rotation;
            _agent.isStopped = true;
            _agent.updateRotation = false;
        }

        private void MoveToNextSearchPoint()
        {
            NavMeshPath path = new NavMeshPath();
            Vector3 heading = _lastKnownVelocity.sqrMagnitude > 0.25f
                ? _lastKnownVelocity.normalized : Vector3.zero;

            for (int i = 0; i < 10; i++)
            {
                Vector2 r = UnityEngine.Random.insideUnitCircle * searchSweepRadius;
                // Bias the sweep toward the player's last direction of travel.
                Vector3 candidate = _searchCenter +
                                    new Vector3(r.x, 0f, r.y) +
                                    heading * (searchSweepRadius * 0.4f);

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, _agent.areaMask))
                    continue;

                if ((hit.position - transform.position).sqrMagnitude < 2.25f)
                    continue;

                if (!NavMesh.CalculatePath(transform.position, hit.position, _agent.areaMask, path) ||
                    path.status != NavMeshPathStatus.PathComplete)
                    continue;

                if (MoveTo(hit.position))
                {
                    ResetPatrolProgress();
                    return;
                }
            }

            MoveTo(_searchCenter);
            ResetPatrolProgress();
        }

        private void RetreatFromCheckedHidingSpot()
        {
            if (_searchSpot == null || _searchSpot.ExitPoint == null)
            {
                EnterPatrol(true);
                return;
            }

            _recentlyCheckedRoom = FindRoom(_searchSpot.ExitPoint.position);
            _avoidCheckedRoomUntil = Time.time + avoidCheckedRoomSeconds;
            _lastNoisyRoom = null;
            _suspectedSpot = null;

            SetState(GhostState.Patrol);
            _nextStalkTime = Time.time + threat.HuntInterval;

            GhostRoom retreatRoom = FindFarthestReachableRoom(_recentlyCheckedRoom);
            _searchSpot = null;

            if (retreatRoom != null && MoveTo(retreatRoom.patrolPosition))
            {
                _previousPatrolRoom = FindRoom(transform.position);
                _currentPatrolRoom = retreatRoom;
                _retreatingFromHidingSpot = true;
                _nextPatrolChoice = Time.time + 2f;
                ResetPatrolProgress();
                Debug.Log($"[GHOST] Retreating to {retreatRoom.name}");
            }
            else
            {

                _retreatingFromHidingSpot = false;
                Debug.LogWarning(
                    "[GHOST] No other reachable patrol room. " +
                    "Assign at least two GhostRooms in different rooms.");
                ChoosePatrolDestination();
            }
        }

        private GhostRoom FindFarthestReachableRoom(GhostRoom excludedRoom)
        {
            if (rooms == null || _agent == null || !_agent.isOnNavMesh)
                return null;

            GhostRoom farthestRoom = null;
            float farthestPathLength = -1f;
            NavMeshPath path = new NavMeshPath();

            foreach (GhostRoom room in rooms)
            {
                if (room == null || room == excludedRoom)
                    continue;

                if (!NavMesh.SamplePosition(
                        room.patrolPosition,
                        out NavMeshHit hit,
                        2f,
                        _agent.areaMask))
                    continue;

                if (!NavMesh.CalculatePath(
                        transform.position,
                        hit.position,
                        _agent.areaMask,
                        path) ||
                    path.status != NavMeshPathStatus.PathComplete)
                    continue;

                float length = 0f;
                for (int i = 1; i < path.corners.Length; i++)
                {
                    length += Vector3.Distance(
                        path.corners[i - 1], path.corners[i]);
                }

                if (length > farthestPathLength)
                {
                    farthestPathLength = length;
                    farthestRoom = room;
                }
            }

            return farthestRoom;
        }

        private void RememberNearbyHidingSpot(Vector3 position)
        {
            if (hidingSpots == null)
                return;

            float closest = 6f;
            HidingSpot candidate = null;

            foreach (HidingSpot spot in hidingSpots)
            {
                if (spot == null || spot.ExitPoint == null)
                    continue;

                float distance = Vector3.Distance(
                    position, spot.ExitPoint.position);

                if (distance < closest)
                {
                    closest = distance;
                    candidate = spot;
                }
            }

            if (candidate != null)
            {
                _suspectedSpot = candidate;
                _suspectedTime = Time.time;
            }
        }

        private bool CanSeePlayer()
        {
            if (playerHiding != null &&
                playerHiding.IsHidden)
                return false;

            Vector3 origin = eyePoint != null
                ? eyePoint.position
                : transform.position + Vector3.up * 1.5f;

            Vector3 eye = playerEye != null
                ? playerEye.position
                : player.position + Vector3.up * 1.5f;

            Vector3 toPlayer = eye - origin;
            float distance = toPlayer.magnitude;

            float effectiveVisionRange = threat.VisionRange;

            if (playerFlashlight != null &&
                playerFlashlight.IsOn)
            {
                effectiveVisionRange += 4f;
            }

            if (distance <= 0.01f ||
                distance > effectiveVisionRange)
            {
                return false;
            }

            // FOV is measured on the horizontal plane only, so height
            // differences between the eyes don't eat into the cone.
            // While chasing, the agent faces its next path corner rather
            // than the player, so a wider cone is used.
            float fov = _state == GhostState.Hunt ? huntFieldOfView
                      : _state == GhostState.Search ||
                        _state == GhostState.Investigate ? alertFieldOfView
                      : fieldOfView;

            Vector3 flatDir = toPlayer; flatDir.y = 0f;
            Vector3 flatFwd = transform.forward; flatFwd.y = 0f;
            float flatDistance = flatDir.magnitude;

            if (flatDistance > closeAwarenessRadius &&
                fov < 360f &&
                flatDir.sqrMagnitude > 0.0001f &&
                Vector3.Angle(flatFwd, flatDir) > fov * 0.5f)
            {
                return false;
            }

            // Several points on the body: one blocked ray (door frame,
            // a prop's edge) no longer hides the whole player.
            Vector3 feet = player.position;
            if (HasLineOfSight(origin, eye)) return true;
            if (HasLineOfSight(origin, Vector3.Lerp(feet, eye, 0.55f))) return true;
            if (HasLineOfSight(origin, Vector3.Lerp(feet, eye, 0.2f))) return true;
            return false;
        }

        private bool HasLineOfSight(Vector3 origin, Vector3 target)
        {
            Vector3 direction = target - origin;
            float distance = direction.magnitude;
            if (distance <= 0.01f)
                return true;

            int count = Physics.RaycastNonAlloc(
                origin, direction / distance, _visionHits,
                distance, visionMask, QueryTriggerInteraction.Ignore);

            float nearest = float.PositiveInfinity;
            Transform nearestHit = null;

            for (int i = 0; i < count; i++)
            {
                Transform t = _visionHits[i].transform;
                // Ignore the ghost's own body colliders.
                if (t == transform || t.IsChildOf(transform))
                    continue;

                if (_visionHits[i].distance < nearest)
                {
                    nearest = _visionHits[i].distance;
                    nearestHit = t;
                }
            }

            return nearestHit == null ||
                   nearestHit == player ||
                   nearestHit.IsChildOf(player);
        }

        private void CapturePlayer()
        {
            if (animationController != null &&
                animationController.TryCaptureAttack())
            {
                return;
            }
            GameEvents.RaisePlayerCaught();
        }

        private void OnNoiseEmitted(
            Vector3 position, float radius)
        {
            if (!_awake ||
                _state == GhostState.Dormant ||
                _state == GhostState.Banished ||
                _state == GhostState.Hunt ||
                _state == GhostState.Assault)
                return;

            if (Vector3.Distance(
                    transform.position, position) > radius)
                return;

            if (_retreatingFromHidingSpot ||
                (_recentlyCheckedRoom != null &&
                 Time.time < _avoidCheckedRoomUntil &&
                 FindRoom(position) == _recentlyCheckedRoom))
                return;

            _lastNoisyRoom = FindRoom(position);
            _lastRoomNoiseTime = Time.time;

            RememberNearbyHidingSpot(position);
            EnterInvestigate(position);
        }

        private void OnWrathStarted(int tier)
        {
            if (!_awake ||
                _state == GhostState.Banished ||
                _state == GhostState.Assault)
                return;

            Debug.Log(
                $"[GHOST] Wrath Tier {tier}: Forced Hunt");

            EnterHunt(true);
        }

        private void OnInactivityCheck()
        {
            if (!_awake ||
                _state == GhostState.Hunt ||
                _state == GhostState.Assault ||
                _state == GhostState.Banished)
                return;

            Debug.Log("[GHOST] 08:00 forced Stalk");
            EnterStalk();
        }
        

        public void ActivateDevilReversed(
            float duration,
            float multiplier)
        {
            _devilSpeedBoostUntil =
                Time.time + Mathf.Max(0f, duration);

            _devilSpeedMultiplier =
                Mathf.Max(1f, multiplier);

            // Alert the ghost without teleporting it.
            // Preserve Assault during the final ritual.
            if (_awake &&
                _agent != null &&
                _agent.isOnNavMesh &&
                _state != GhostState.Banished &&
                _state != GhostState.Assault)
            {
                EnterHunt(true);
            }

            Debug.Log(
                "[GHOST] Devil Reversed: boosted speed, " +
                "forced hunt from current position.");
        }

        
        private void OnFateResolved(FateOutcome outcome)
        {
            RunState run = GameRunManager.Run;

            // This event handles Wheel of Fortune only.
            if (!_awake ||
                run == null ||
                run.majorCardID != "WheelOfFortune")
            {
                return;
            }

            if (outcome == FateOutcome.Upright)
            {
                _banishUntil = Time.time + 30f;

                SetState(GhostState.Banished);

                Debug.Log(
                    "[GHOST] Wheel Upright: " +
                    "banished for 30 seconds.");
            }
            else if (outcome == FateOutcome.Reversed)
            {
                // Hunt from the current location.
                EnterHunt(true);

                _forcedKnowledgeUntil = Time.time + 5f;

                Debug.Log(
                    "[GHOST] Wheel Reversed: forced hunt " +
                    "from current position.");
            }
        }
        
        
        private void UpdateAssault(bool seesPlayer)
        {
            if (altarTarget == null || !_agent.isOnNavMesh)
                return;

            // Ritual shockwave stun.
            if (Time.time < _exorcismStunnedUntil)
            {
                _agent.isStopped = true;
                return;
            }

            bool protectedByRitual =
                exorcism != null &&
                exorcism.IsProtectionActive;

            float distanceToAltar = Vector3.Distance(
                transform.position,
                altarTarget.position);

            // During the first 2 seconds of a phase,
            // the ghost cannot enter the ritual circle.
            if (protectedByRitual)
            {
                float protectionDistance =
                    exorcism.RitualRadius + 0.5f;

                if (distanceToAltar <= protectionDistance)
                {
                    _agent.isStopped = true;
                    return;
                }
            }

            // Capture at close range unless the
            // current ritual phase provides protection.
            if (!protectedByRitual &&
                seesPlayer &&
                Vector3.Distance(
                    transform.position,
                    player.position) <= captureDistance)
            {
                Debug.Log(
                    "[GHOST] Player captured during exorcism!");

                CapturePlayer();
                return;
            }
            
            if (Time.time >= _nextAssaultUpdate ||
                _agent.isStopped)
            {
                MoveTo(altarTarget.position);

                _nextAssaultUpdate =
                    Time.time + destinationRefresh;
            }
        }

        private GhostRoom FindRoom(Vector3 position)
        {
            if (rooms == null)
                return null;

            GhostRoom nearest = null;
            float nearestDistance = float.PositiveInfinity;

            foreach (GhostRoom room in rooms)
            {
                if (room == null)
                    continue;

                if (room.Contains(position))
                    return room;

                float distance = Vector3.Distance(
                    position, room.patrolPosition);

                if (distance < nearestDistance)
                {
                    nearest = room;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        private bool MoveTo(Vector3 position)
        {
            if (!_agent.isOnNavMesh)
                return false;

            if (!NavMesh.SamplePosition(
                    position, out NavMeshHit hit,
                    2f, _agent.areaMask))
                return false;

            _agent.updateRotation = true;
            _agent.isStopped = false;
            if (!_agent.SetDestination(hit.position))
                return false;

            _requestedDestination = hit.position;
            _hasRequestedDestination = true;
            return true;
        }

        private bool ReachedDestination()
        {
            if (!_agent.isOnNavMesh || _agent.pathPending ||
                !_hasRequestedDestination)
                return false;

            float tolerance = _agent.stoppingDistance + 0.3f;

            if (_agent.hasPath &&
                !float.IsInfinity(_agent.remainingDistance) &&
                _agent.remainingDistance <= tolerance)
                return true;

            if (Vector3.Distance(transform.position, _requestedDestination) <= tolerance)
                return true;
            
            return !_agent.hasPath && _agent.velocity.sqrMagnitude < 0.01f;
        }

        private void WarpToFarthestSpawn()
        {
            if (spawnPoints == null ||
                spawnPoints.Length == 0 ||
                !_agent.isOnNavMesh)
                return;

            if (!NavMesh.SamplePosition(
                    player.position,
                    out NavMeshHit playerHit,
                    3f,
                    _agent.areaMask))
                return;

            float farthestDistance = -1f;
            Vector3 bestPosition = transform.position;

            NavMeshPath path = new NavMeshPath();

            foreach (Transform spawn in spawnPoints)
            {
                if (spawn == null)
                    continue;

                if (!NavMesh.SamplePosition(
                        spawn.position,
                        out NavMeshHit spawnHit,
                        2f,
                        _agent.areaMask))
                    continue;

                if (!NavMesh.CalculatePath(
                        spawnHit.position,
                        playerHit.position,
                        _agent.areaMask,
                        path) ||
                    path.status != NavMeshPathStatus.PathComplete)
                    continue;

                float length = 0f;

                for (int i = 1; i < path.corners.Length; i++)
                {
                    length += Vector3.Distance(
                        path.corners[i - 1],
                        path.corners[i]);
                }

                if (length > farthestDistance)
                {
                    farthestDistance = length;
                    bestPosition = spawnHit.position;
                }
            }

            if (farthestDistance < 0f)
            {
                Debug.LogWarning(
                    "[GHOST] No reachable spawn point found.");
                return;
            }

            if (farthestDistance < 20f)
            {
                Debug.LogWarning(
                    "[GHOST] Farthest spawn is under 20m. " +
                    "Okay for a small test map; fix in final house.");
            }

            _agent.Warp(bestPosition);

            Debug.Log(
                $"[GHOST] Spawn path distance: " +
                $"{farthestDistance:0.0}m");
        }

#if UNITY_EDITOR
        [ContextMenu("DEBUG/Force Hunt")]
        private void DebugForceHunt()
        {
            if (Application.isPlaying && _awake)
                EnterHunt(true);
        }

        [ContextMenu("DEBUG/Force Stalk")]
        private void DebugForceStalk()
        {
            if (Application.isPlaying && _awake)
                EnterStalk();
        }
        
        [ContextMenu("DEBUG/Print Room Reachability")]
        private void DebugRoomReachability()
        {
            NavMeshPath path = new NavMeshPath();
            foreach (GhostRoom room in rooms)
            {
                if (room == null) continue;
                bool sampled = NavMesh.SamplePosition(room.patrolPosition, out NavMeshHit hit, 2f, _agent.areaMask);
                string status = sampled
                    ? (NavMesh.CalculatePath(transform.position, hit.position, _agent.areaMask, path)
                        ? path.status.ToString() : "NoPath")
                    : "NOT ON NAVMESH";
                Debug.Log($"[GHOST] {room.name}: {status}");
            }
        }
#endif
    }
}