using UnityEngine;
using Debug = UnityEngine.Debug;

namespace LuckyNumber
{
    public class GameRunManager : MonoBehaviour
    {
        public static RunState Run { get; private set; }

        private const float WarningTime = 270f;
        private const float HauntingTime = 300f;
        private const float InactivityTime = 480f;

        private bool _warningTriggered;
        private bool _inactivityChecked;
        private bool _inspectionOpen;

        private bool _awakeningPending;
        private float _awakeningDelay;
        private int _creepMinutesProcessed;

        private void Awake()
        {
            Run = new RunState();
        }

        private void OnEnable()
        {
            GameEvents.RunGenerated += OnRunGenerated;
            GameEvents.InspectionViewChanged += OnInspectionChanged;
            GameEvents.PlayerCaught += OnPlayerCaught;
            GameEvents.ExorcismComplete += OnExorcismComplete;
            GameEvents.EscapeComplete += OnEscapeComplete;
        }

        private void Start()
        {
            GameEvents.RaisePhaseChanged(Run.Phase);
            Debug.Log("[RUN] CardSelect");
        }

        private void OnDisable()
        {
            GameEvents.RunGenerated -= OnRunGenerated;
            GameEvents.InspectionViewChanged -= OnInspectionChanged;
            GameEvents.PlayerCaught -= OnPlayerCaught;
            GameEvents.ExorcismComplete -= OnExorcismComplete;
            GameEvents.EscapeComplete -= OnEscapeComplete;
        }

        private void OnDestroy()
        {
            Run = null;
        }

        private void Update()
        {
            if (!ClockIsRunning())
            {
                return;
            }
            
            Run.ElapsedSeconds += Time.deltaTime;

            if (Run.Phase == RunPhase.Preparation)
            {
                UpdatePreparation();
            }

            if (Run.Phase == RunPhase.Haunting || Run.Phase == RunPhase.Exorcism)
            {
                UpdateHauntingEvents();
            }
        }

        private bool ClockIsRunning()
        {
            return Run.Phase == RunPhase.Preparation ||
                   Run.Phase == RunPhase.Haunting ||
                   Run.Phase == RunPhase.Exorcism;
        }

        private void ChangedPhase(RunPhase next)
        {
            Run.Phase = next;
            Debug.Log($"[RUN] Phase: {next}");
            GameEvents.RaisePhaseChanged(next);
        }

        public void BeginGeneration()
        {
            Debug.Log("[RUN] Begin Generation Entered");
            if (Run.Phase != RunPhase.CardSelect)
            {
                return;
            }
            ChangedPhase(RunPhase.Generate);
        }

        public void OnRunGenerated(RunState generated)
        {
            if (Run.Phase != RunPhase.Generate || generated != Run)
            {
                return;
            }
            BeginPreparation();
        }

        public void BeginPreparation()
        {   Debug.Log("[RUN] Preparation Entered");

            if (Run.Phase != RunPhase.Generate)
            {
                return;
            }

            Run.ElapsedSeconds = 0f;
             _warningTriggered = false;
             _inactivityChecked = false;
             _inspectionOpen = false;
             _awakeningPending = false;
             _awakeningDelay = 0f;
             _creepMinutesProcessed = 0;
             
             ChangedPhase(RunPhase.Preparation);
        }

        private void UpdatePreparation()
        {
            if (!_warningTriggered && Run.ElapsedSeconds >= WarningTime)
            {
                _warningTriggered = true;
                Debug.Log($"[RUN] Warning: {Run.ElapsedSeconds}s");
                GameEvents.RaisePreparationWarning();
            }

            if (!_awakeningPending && Run.ElapsedSeconds >= HauntingTime)
            {
                if (_inspectionOpen)
                {
                    _awakeningPending = true;
                    _awakeningDelay = 0f;
                }
                else
                {
                    AwakenGhost();
                }
            }

            if (_awakeningPending)
            {
                _awakeningDelay += Time.deltaTime;
                if (!_inspectionOpen || _awakeningDelay >= 3f)
                {
                    AwakenGhost();
                }
            }
        }

        private void AwakenGhost()
        {
            if (Run.Phase != RunPhase.Preparation)
            {
                return;
            }
            
            _awakeningPending = false;
            
            ChangedPhase(RunPhase.Haunting);
            GameEvents.RaiseGhostAwakened();
            
            Debug.Log("[RUN] Ghost awakened at 05:00");
        }

        private void UpdateHauntingEvents()
        {
            if (!_inactivityChecked && Run.ElapsedSeconds >= InactivityTime)
            {
                _inactivityChecked = true;

                if (Run.offeringsSubmitted == 0)
                {
                    Debug.Log("[Run] 08:00 inactivity Penalty due");
                    GameEvents.RaiseInactivityCheckDue();
                }
            }
            
            int elapsedCreepMinutes = Mathf.Max(0, Mathf.FloorToInt((Run.ElapsedSeconds - HauntingTime) / 60f));

            while (_creepMinutesProcessed < elapsedCreepMinutes)
            {
                _creepMinutesProcessed++;
                GameEvents.RaiseTimeCreepTick();
            }
        }

        private void OnInspectionChanged(bool isOpen)
        {
            _inspectionOpen = isOpen;
            if (!_inspectionOpen && _awakeningPending)
            {
                AwakenGhost();
            }
        }

        public void BeginExorcism()
        {
            if (Run.Phase == RunPhase.Haunting)
            {
                ChangedPhase(RunPhase.Exorcism);
            }
        }

        public void AbortExorcism()
        {
            if (Run.Phase == RunPhase.Exorcism)
            {
                ChangedPhase(RunPhase.Haunting);
            }
        }

        private void OnPlayerCaught()
        {
            if (Run.Phase == RunPhase.Haunting || Run.Phase == RunPhase.Exorcism)
            {
                EndRun(RunEnding.Death);
            }
        }

        private void OnExorcismComplete()
        {
            if (Run.Phase == RunPhase.Exorcism)
            {
                EndRun(RunEnding.Exorcism);
            }
        }

        private void OnEscapeComplete()
        {
            if (Run.Phase == RunPhase.Haunting)
            {
                EndRun(RunEnding.Escape);
            }
        }

        public void EndRun(RunEnding ending)
        {
            if (Run.Phase == RunPhase.Ending)
            {
                return;
            }

            Run.Ending = ending;
            
            ChangedPhase(RunPhase.Ending);
            GameEvents.RaiseRunEnded(ending);

            Debug.Log($"[Run] Ending: {ending}");
        }

        public bool CompleteCardSelection(int luckyNumber, MinorSuit suit, string majorCardId)
        {
            if (Run == null || Run.Phase != RunPhase.CardSelect)
            {
                return false;
            }

            if (luckyNumber < 1 || luckyNumber > 9 || suit == MinorSuit.None || string.IsNullOrWhiteSpace(majorCardId))
            {
                Debug.LogError($"[Run] Invalid card selection: {luckyNumber}, {suit}, {majorCardId}");
                return false;
            }

            Run.luckyNumber = luckyNumber;
            Run.selectedSuit = suit;
            Run.majorCardID = majorCardId;
            Run.majorOutcome = FateOutcome.Unrolled;
            
            BeginGeneration();
            
            // Fired after entering Generate so the future RunGenerator receives the correct phase
            
            GameEvents.RaiseCardsChosen(Run);
            Debug.Log($"[Run] Cards chosen: {luckyNumber}, {suit}, {majorCardId}");
            return true;
        }
    
#if UNITY_EDITOR
        [ContextMenu("DEBUG/Start Preparation")]
        private void DebugStartPreparation()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (Run.Phase == RunPhase.CardSelect)
            {
                BeginGeneration();
            }

            if (Run.Phase == RunPhase.Generate)
            {
                BeginPreparation();
            }
        }

        [ContextMenu("DEBUG/Jump to 04:29")]
        private void DebugWarning()
        {
            if (Application.isPlaying)
            {
                Run.ElapsedSeconds = 269f;
            }
        }

        [ContextMenu("DEBUG/Jump to 04:59")]
        private void DebugAwakening()
        {
            if (Application.isPlaying)
            {
                Run.ElapsedSeconds = 299f;
            }
        }
        
        [ContextMenu("DEBUG/Jump to 07:59")]
        private void DebugInactivity()
        {
            if (Application.isPlaying && Run.Phase == RunPhase.Haunting)
            {
                Run.ElapsedSeconds = 479f;
            }
        }
        
        [ContextMenu("DEBUG/Simulate Inspection Open")]
        private void DebugOpenInspection()
        {
            if (Application.isPlaying)
            {
                OnInspectionChanged(true);
            }
        }
        
        [ContextMenu("DEBUG/Simulate Inspection Close")]
        private void DebugCloseInspection()
        {
            if (Application.isPlaying)
            {
                OnInspectionChanged(false);
            }
        }
        
        [ContextMenu("DEBUG/Register Test Offering")]
        private void DebugOffering()
        {
            if (Application.isPlaying)
                Run.offeringsSubmitted++;
        }
        
        [ContextMenu("DEBUG/Simulate Capture")]
        private void DebugCapture()
        {
            if (Application.isPlaying)
                GameEvents.RaisePlayerCaught();
        }
#endif    
    }
}
