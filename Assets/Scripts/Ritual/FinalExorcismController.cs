
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LuckyNumber
{
    public class FinalExorcismController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameRunManager runManager;
        [SerializeField] private GhostAI ghost;
        [SerializeField] private Transform player;
        [SerializeField] private Transform ritualCenter;

        [Header("Ritual Settings")]
        [SerializeField] private float ritualRadius = 2.5f;
        [SerializeField] private float beginHoldSeconds = 1f;
        [SerializeField] private float phaseDuration = 6f;
        [SerializeField] private float protectionSeconds = 2f;
        [SerializeField] private float shockwaveRadius = 8f;
        [SerializeField] private float stunSeconds = 3f;

        [Header("Phase Effects")]
        [SerializeField] private Light[] phaseCandles = new Light[3];

        [Header("HUD")]
        [SerializeField] private TMP_Text ritualPrompt;
        [SerializeField] private TMP_Text ritualProgress;
        [SerializeField] private TMP_Text endingText;

        private const int TotalPhases = 3;

        private int _completedPhases;
        private float _beginProgress;
        private float _currentPhaseProgress;

        private bool _channeling;
        private bool _protectionStarted;
        private float _protectionUntil;
        private bool _finished;

        public bool IsChanneling => _channeling;

        public bool IsProtectionActive =>
            _channeling &&
            Time.time < _protectionUntil &&
            GameRunManager.Run != null &&
            GameRunManager.Run.Phase == RunPhase.Exorcism;

        public float RitualRadius => ritualRadius;

        private void OnEnable()
        {
            GameEvents.RunGenerated += OnRunGenerated;
            GameEvents.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            GameEvents.RunGenerated -= OnRunGenerated;
            GameEvents.PhaseChanged -= OnPhaseChanged;
        }

        private void Start()
        {
            ResetRitual();
        }

        private void OnRunGenerated(RunState run)
        {
            ResetRitual();
        }

        private void ResetRitual()
        {
            _completedPhases = 0;
            _beginProgress = 0f;
            _currentPhaseProgress = 0f;
            _channeling = false;
            _protectionStarted = false;
            _protectionUntil = 0f;
            _finished = false;

            if (phaseCandles != null)
            {
                foreach (Light candle in phaseCandles)
                {
                    if (candle != null)
                        candle.enabled = false;
                }
            }

            SetPrompt("");
            SetProgress("");

            if (endingText != null)
            {
                endingText.text = "";
                endingText.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (ghost != null && ghost.IsAttacking)
                return;
            
            RunState run = GameRunManager.Run;

            if (_finished || run == null ||
                player == null || ritualCenter == null ||
                Keyboard.current == null)
            {
                return;
            }

            if (run.Phase == RunPhase.Haunting &&
                run.ritualProgress >= 3)
            {
                UpdateBeginRitual();
            }
            else if (run.Phase == RunPhase.Exorcism)
            {
                UpdateChanneling();
            }
            else
            {
                _beginProgress = 0f;
                _channeling = false;

                SetPrompt("");
                SetProgress("");
            }
        }

        private bool PlayerInsideCircle()
        {
            Vector3 a = player.position;
            Vector3 b = ritualCenter.position;

            // Prevent interaction through floors.
            if (Mathf.Abs(a.y - b.y) > 2f)
                return false;

            Vector2 playerXZ = new Vector2(a.x, a.z);
            Vector2 centerXZ = new Vector2(b.x, b.z);

            return Vector2.Distance(
                playerXZ, centerXZ) <= ritualRadius;
        }

        private void UpdateBeginRitual()
        {
            if (!PlayerInsideCircle())
            {
                UpdateCurrentCandle(false);
                _beginProgress = 0f;
                SetPrompt("");
                SetProgress("");
                return;
            }

            bool holdingE = Keyboard.current.eKey.isPressed;

            if (!holdingE)
            {
                _beginProgress = 0f;

                SetPrompt(
                    "[Hold E] Begin the Exorcism");

                if (_completedPhases > 0 ||
                    _currentPhaseProgress > 0f)
                {
                    SetProgress(
                        $"Ritual progress: " +
                        $"{_completedPhases}/3 phases completed");
                }

                return;
            }

            _beginProgress += Time.deltaTime;

            float percentage = Mathf.Clamp01(
                _beginProgress / beginHoldSeconds) * 100f;

            SetPrompt(
                $"Beginning Exorcism... {percentage:0}%");

            if (_beginProgress >= beginHoldSeconds)
            {
                BeginRitual();
            }
        }

        private void BeginRitual()
        {
            if (runManager == null)
            {
                Debug.LogError(
                    "[EXORCISM] GameRunManager missing.");
                return;
            }

            _beginProgress = 0f;
            _channeling = false;

            runManager.BeginExorcism();

            Debug.Log(
                $"[EXORCISM] Ritual started. " +
                $"Completed phases: {_completedPhases}/3");

            SetPrompt("[Hold E] Channel the Ritual");
        }
        
        private void UpdateCurrentCandle(bool channeling)
        {
            if (phaseCandles == null ||
                _completedPhases >= phaseCandles.Length)
                return;

            Light candle = phaseCandles[_completedPhases];

            if (candle == null)
                return;

            candle.enabled = channeling;

            if (channeling)
            {
                // Flicker while the player holds E.
                candle.intensity =
                    2f + Mathf.Sin(Time.time * 9f) * 0.4f;
            }
        }
        
        private void UpdateChanneling()
        {
            if (!PlayerInsideCircle())
            {
                _channeling = false;
                _beginProgress = 0f;

                SetPrompt("You left the ritual circle!");
                SetProgress("");

                if (runManager != null)
                    runManager.AbortExorcism();

                Debug.Log(
                    "[EXORCISM] Interrupted by leaving circle.");
                return;
            }

            bool holdingE = Keyboard.current.eKey.isPressed;

            if (!holdingE)
            {
                _channeling = false;
                UpdateCurrentCandle(false);

                SetPrompt("[Hold E] Continue Channeling");
                UpdateProgressText();
                return;
            }
            _channeling = true;
            UpdateCurrentCandle(true);
        
            if (!_protectionStarted)
            {
                _protectionStarted = true;
                _protectionUntil =
                    Time.time + protectionSeconds;

                Debug.Log(
                    $"[EXORCISM] Phase " +
                    $"{_completedPhases + 1}/3 started.");
            }

            _currentPhaseProgress += Time.deltaTime;

            SetPrompt("CHANNELING THE EXORCISM");
            UpdateProgressText();

            if (_currentPhaseProgress >= phaseDuration)
            {
                CompletePhase();
            }
        }

        private void CompletePhase()
        {
            _completedPhases++;

            _currentPhaseProgress = 0f;
            _channeling = false;

            // Reset protection for the NEXT phase.
            _protectionStarted = false;
            _protectionUntil = 0f;

            // Light one manually placed candle.
            int candleIndex = _completedPhases - 1;

            if (phaseCandles != null &&
                candleIndex < phaseCandles.Length &&
                phaseCandles[candleIndex] != null)
            {
                phaseCandles[candleIndex].enabled = true;
                phaseCandles[candleIndex].intensity = 2.5f;            }

            // Shockwave stuns the ghost if nearby.
            if (ghost != null && ritualCenter != null)
            {
                float distance = Vector3.Distance(
                    ghost.transform.position,
                    ritualCenter.position);

                if (distance <= shockwaveRadius)
                {
                    ghost.StunFromExorcism(stunSeconds);

                    Debug.Log(
                        "[EXORCISM] Shockwave stunned ghost.");
                }
            }

            Debug.Log(
                $"[EXORCISM] Phase {_completedPhases}/3 COMPLETE");

            if (_completedPhases >= TotalPhases)
            {
                CompleteExorcism();
            }
            else
            {
                SetPrompt(
                    $"PHASE {_completedPhases} COMPLETE!");

                UpdateProgressText();
            }
        }

        private void CompleteExorcism()
        {
            if (_finished)
                return;

            _finished = true;
            _channeling = false;

            SetPrompt("");
            SetProgress("");

            Debug.Log(
                "[EXORCISM] SUCCESS! Ghost exorcised.");

            // GameRunManager listens to this event
            // and ends the run with RunEnding.Exorcism.
            GameEvents.RaiseExorcismComplete();
        }

        private void UpdateProgressText()
        {
            int currentPhase = Mathf.Min(
                _completedPhases + 1, TotalPhases);

            float remaining = Mathf.Max(
                0f, phaseDuration - _currentPhaseProgress);

            SetProgress(
                $"PHASE {currentPhase}/3\n" +
                $"{remaining:0.0}s remaining");
        }

        private void SetPrompt(string text)
        {
            if (ritualPrompt != null)
                ritualPrompt.text = text;
        }

        private void SetProgress(string text)
        {
            if (ritualProgress != null)
                ritualProgress.text = text;
        }

        private void OnPhaseChanged(RunPhase phase)
        {
            if (phase != RunPhase.Ending)
                return;

            _channeling = false;
            _finished = true;

            SetPrompt("");
            SetProgress("");

            if (endingText == null ||
                GameRunManager.Run == null)
            {
                return;
            }

            RunEnding ending = GameRunManager.Run.Ending;

            if (ending == RunEnding.Exorcism)
            {
                endingText.text =
                    "EXORCISM COMPLETE\n" +
                    "The house is finally silent.";
            }
            else if (ending == RunEnding.Death)
            {
                endingText.text =
                    "YOU WERE TAKEN\n" +
                    "The ritual remains unfinished.";
            }
            else
            {
                return;
            }

            endingText.gameObject.SetActive(true);
        }

#if UNITY_EDITOR

        [ContextMenu("DEBUG/Print Ritual State")]
        private void DebugPrintState()
        {
            Debug.Log(
                $"[EXORCISM] Completed={_completedPhases}/3 " +
                $"Progress={_currentPhaseProgress:0.0}s " +
                $"Channeling={_channeling} " +
                $"Protected={IsProtectionActive}");
        }

#endif
    }
}
