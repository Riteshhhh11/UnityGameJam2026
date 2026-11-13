
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LuckyNumber
{
    public class EscapeManager : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private PlayerHidingController playerHiding;

        [Header("Key Containers")]
        [SerializeField] private KeyContainerSet keyContainerSet;
        [SerializeField] private EscapeSearchable[] containers =
            new EscapeSearchable[12];

        [Header("Front Exit")]
        [SerializeField] private EscapeExitDoor frontExit;

        [Header("Interaction")]
        [SerializeField] private float interactionRange = 3f;
        [SerializeField] private LayerMask interactionMask = ~0;
        [SerializeField] private float searchHoldSeconds = 1.5f;
        [SerializeField] private float unlockHoldSeconds = 4f;

        [Header("Noise")]
        [SerializeField] private float searchNoiseRadius = 6f;
        [SerializeField] private float unlockNoiseRadius = 12f;

        [Header("HUD")]
        [SerializeField] private TMP_Text escapePrompt;
        [SerializeField] private TMP_Text keyStatus;
        [SerializeField] private TMP_Text escapeEndingText;

        [Header("Key Notification")]
        [SerializeField, Min(0.1f)] private float keyToastSeconds = 3f;
        [SerializeField, Min(0.1f)] private float keyFadeOutSeconds = 0.8f;

        [Header("Optional Audio")]
        [SerializeField] private AudioSource doorUnlockSound;

        private Component _focused;
        private float _hold;
        private bool _needsRelease;
        private bool _inspectionOpen;

        private string _feedback;
        private float _feedbackUntil;
        private float _keyToastUntil;

        private void OnEnable()
        {
            GameEvents.RunGenerated += OnRunGenerated;
            GameEvents.PhaseChanged += OnPhaseChanged;
            GameEvents.InspectionViewChanged += OnInspectionChanged;
        }

        private void OnDisable()
        {
            GameEvents.RunGenerated -= OnRunGenerated;
            GameEvents.PhaseChanged -= OnPhaseChanged;
            GameEvents.InspectionViewChanged -= OnInspectionChanged;
        }

        private void Start()
        {
            SetPrompt("");
            UpdateKeyStatus();

            if (escapeEndingText != null)
            {
                escapeEndingText.text = "";
                escapeEndingText.gameObject.SetActive(false);
            }
        }

        private void OnRunGenerated(RunState run)
        {
            if (run == null)
                return;

            run.hasKey = false;

            ResetInteraction();

            _inspectionOpen = false;
            _feedback = "";
            _feedbackUntil = 0f;
            _keyToastUntil = 0f;

            if (containers != null)
            {
                foreach (EscapeSearchable container in containers)
                {
                    if (container != null)
                        container.ResetForRun();
                }
            }

            if (frontExit != null)
                frontExit.ResetForRun();

            ValidateContainerSetup(run);
            UpdateKeyStatus();

            if (escapeEndingText != null)
                escapeEndingText.gameObject.SetActive(false);

            Debug.Log("[ESCAPE] Escape route initialized.");
        }

        private void Update()
        {
            // Update the brief key notification even if no object is focused.
            // This is purely visual; run.hasKey stays true for unlocking.
            UpdateKeyStatus();

            RunState run = GameRunManager.Run;

            if (run == null ||
                (run.Phase != RunPhase.Preparation &&
                 run.Phase != RunPhase.Haunting))
            {
                ResetInteraction();
                return;
            }

            if (_inspectionOpen ||
                (playerHiding != null && playerHiding.IsHidden))
            {
                ResetInteraction();
                return;
            }

            if (playerCamera == null ||
                Keyboard.current == null)
            {
                ResetInteraction();
                return;
            }

            bool holdingE = Keyboard.current.eKey.isPressed;

            // Require releasing E between interactions.
            if (!holdingE)
                _needsRelease = false;

            FindTarget(holdingE);

            if (_focused == null)
            {
                SetPrompt("");
                return;
            }

            if (Time.time < _feedbackUntil)
            {
                SetPrompt(_feedback);
                return;
            }

            EscapeSearchable container =
                _focused as EscapeSearchable;

            if (container != null)
            {
                UpdateContainerSearch(container, run, holdingE);
                return;
            }

            EscapeExitDoor door =
                _focused as EscapeExitDoor;

            if (door != null)
            {
                UpdateDoorUnlock(door, run, holdingE);
            }
        }

        private void FindTarget(bool holdingE)
        {
            Component newFocus = null;

            if (Physics.Raycast(
                playerCamera.transform.position,
                playerCamera.transform.forward,
                out RaycastHit hit,
                interactionRange,
                interactionMask,
                QueryTriggerInteraction.Ignore))
            {
                EscapeSearchable container =
                    hit.collider.GetComponentInParent<EscapeSearchable>();

                if (container != null)
                {
                    newFocus = container;
                }
                else
                {
                    newFocus =
                        hit.collider.GetComponentInParent<EscapeExitDoor>();
                }
            }

            if (newFocus != _focused)
            {
                _focused = newFocus;
                _hold = 0f;

                // Prevent holding E while switching targets.
                if (holdingE)
                    _needsRelease = true;
            }
        }

        private void UpdateContainerSearch(
            EscapeSearchable container,
            RunState run,
            bool holdingE)
        {
            SetSearchAudio(
                holdingE && !_needsRelease && !container.Searched
                    ? container
                    : null);
            if (container.Searched)
            {
                _hold = 0f;
                SetPrompt("Already searched");
                return;
            }

            if (!holdingE || _needsRelease)
            {
                _hold = 0f;
                SetPrompt(
                    $"[Hold E] Search {container.DisplayName}");
                return;
            }

            _hold += Time.deltaTime;

            float progress = Mathf.Clamp01(
                _hold / searchHoldSeconds);

            SetPrompt(
                $"Searching {container.DisplayName}... " +
                $"{progress * 100f:0}%");

            if (_hold < searchHoldSeconds)
                return;

            _hold = 0f;
            _needsRelease = true;

            bool foundKey =
                container.ContainerId == run.keyContainerID;

            SetSearchAudio(null);
            container.CompleteSearch(foundKey);

            // Noise is emitted whether the key is found or not.
            GameEvents.RaiseNoiseEmitted(
                container.transform.position,
                searchNoiseRadius);

            Debug.Log(
                $"[ESCAPE] Searched container " +
                $"{container.ContainerId} | Key={foundKey}");

            if (foundKey)
            {
                run.hasKey = true;

                // Show one clean, timed notification instead of repeating
                // the key message in both EscapePrompt and KeyStatus.
                _keyToastUntil = Time.time + keyToastSeconds;
                _feedback = "";
                _feedbackUntil = 0f;

                Debug.Log("[ESCAPE] Key acquired.");

                UpdateKeyStatus();
            }
            else
            {
                _feedback = "Nothing here.";
                _feedbackUntil = Time.time + 1.2f;
            }

            SetPrompt(_feedback);
        }

        private void UpdateDoorUnlock(
            EscapeExitDoor door,
            RunState run,
            bool holdingE)
        {
            if (run.Phase == RunPhase.Preparation)
            {
                _hold = 0f;
                SetPrompt(
                    "The front door is chained until 05:00.");
                return;
            }

            if (!run.hasKey)
            {
                _hold = 0f;
                SetPrompt(
                    "The door is locked. Find the key.");
                return;
            }

            if (!holdingE || _needsRelease)
            {
                _hold = 0f;
                SetPrompt("[Hold E] Unlock Front Door");
                return;
            }

            _hold += Time.deltaTime;

            float progress = Mathf.Clamp01(
                _hold / unlockHoldSeconds);

            SetPrompt(
                $"UNLOCKING... {progress * 100f:0}%");

            if (_hold < unlockHoldSeconds)
                return;

            _hold = 0f;
            _needsRelease = true;

            door.UnlockAndOpen();

            if (doorUnlockSound != null)
                doorUnlockSound.Play();

            GameEvents.RaiseNoiseEmitted(
                door.transform.position,
                unlockNoiseRadius);

            Debug.Log("[ESCAPE] ESCAPE COMPLETE");

            // GameRunManager receives this event and
            // sets RunEnding.Escape.
            GameEvents.RaiseEscapeComplete();
        }

        private void ValidateContainerSetup(RunState run)
        {
            HashSet<int> ids = new HashSet<int>();

            if (containers == null || containers.Length != 12)
            {
                Debug.LogError(
                    "[ESCAPE] Assign exactly 12 scene containers.");
                return;
            }

            foreach (EscapeSearchable container in containers)
            {
                if (container == null)
                {
                    Debug.LogError(
                        "[ESCAPE] A scene container is missing.");
                    continue;
                }

                if (container.ContainerId < 0 ||
                    !ids.Add(container.ContainerId))
                {
                    Debug.LogError(
                        $"[ESCAPE] Invalid or duplicate ID: " +
                        $"{container.ContainerId}");
                }
            }

            if (keyContainerSet != null &&
                keyContainerSet.Containers != null)
            {
                foreach (KeyContainerEntry entry
                         in keyContainerSet.Containers)
                {
                    if (entry != null &&
                        !ids.Contains(entry.containerId))
                    {
                        Debug.LogError(
                            $"[ESCAPE] Missing scene container " +
                            $"for asset ID {entry.containerId}");
                    }
                }
            }

            if (!ids.Contains(run.keyContainerID))
            {
                Debug.LogError(
                    $"[ESCAPE] The key was assigned to ID " +
                    $"{run.keyContainerID}, but no scene " +
                    "container has that ID!");
            }
        }

        private void UpdateKeyStatus()
        {
            if (keyStatus == null)
                return;

            RunState run = GameRunManager.Run;
            bool gameplay = run != null &&
                (run.Phase == RunPhase.Preparation ||
                 run.Phase == RunPhase.Haunting);

            float remaining = _keyToastUntil - Time.time;
            bool show = gameplay && run.hasKey && remaining > 0f;

            string display = show ? "KEY ACQUIRED" : "";
            if (keyStatus.text != display)
                keyStatus.text = display;

            // Full opacity first, then fade out during the last seconds.
            keyStatus.alpha = show
                ? Mathf.Clamp01(remaining / Mathf.Max(0.1f, keyFadeOutSeconds))
                : 0f;
        }

        private void SetPrompt(string message)
        {
            if (escapePrompt != null)
                escapePrompt.text = message;
        }

        private void ResetInteraction()
        {
            _focused = null;
            SetSearchAudio(null);
            _hold = 0f;
            _needsRelease = false;
            SetPrompt("");
        }

        private void OnInspectionChanged(bool open)
        {
            _inspectionOpen = open;

            if (open)
                ResetInteraction();
        }
        
        private EscapeSearchable _searchAudioTarget;

        private void SetSearchAudio(EscapeSearchable target)
        {
            if (_searchAudioTarget == target)
                return;

            if (_searchAudioTarget != null)
            {
                _searchAudioTarget.StopSearchAudio();
            }

            _searchAudioTarget = target;

            if (_searchAudioTarget != null)
            {
                _searchAudioTarget.StartSearchAudio();
            }
        }


        private void OnPhaseChanged(RunPhase phase)
        {
            if (phase != RunPhase.Ending)
                return;

            ResetInteraction();

            if (GameRunManager.Run == null ||
                GameRunManager.Run.Ending != RunEnding.Escape)
            {
                return;
            }

            if (escapeEndingText != null)
            {
                escapeEndingText.text =
                    "YOU ESCAPED\n" +
                    "The ghost remains in the house.";

                escapeEndingText.gameObject.SetActive(true);
            }

            Debug.Log("[ESCAPE] Ending displayed.");
        }

#if UNITY_EDITOR
        [ContextMenu("DEBUG/Print Key Location")]
        private void DebugPrintKey()
        {
            if (!Application.isPlaying ||
                GameRunManager.Run == null)
                return;

            Debug.Log(
                $"[ESCAPE DEBUG] Key container ID: " +
                $"{GameRunManager.Run.keyContainerID}");
        }
#endif
    }
}
