
using System;
using System.Collections.Generic;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LuckyNumber
{
    public class MajorArcanaManager : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private StarterAssetsInputs playerInputs;
        [SerializeField] private PlayerStamina stamina;
        [SerializeField] private GhostThreatManager threat;

        [Header("Major Arcana HUD")]
        [SerializeField] private TMP_Text majorCardStatus;
        [SerializeField] private TMP_Text fateAnnouncement;
        [SerializeField] private TMP_Text fateClue;

        [Header("Clue Information")]
        [SerializeField] private OmenInteractable[] omens;
        [SerializeField] private OmenArchetype[] omenDefinitions;
        [SerializeField] private KeyContainerSet keyContainers;

        [Header("House Effects")]
        [SerializeField] private Transform player;
        [SerializeField] private Light[] houseLights;
        [SerializeField] private Light playerFlashlight;
        [SerializeField] private DoorInteractable[] doorsToSlam;

        [Header("Timing")]
        [SerializeField] private float invocationHold = 1.5f;
        [SerializeField] private float uprightLightDuration = 30f;
        [SerializeField] private float reversedBlackoutDuration = 20f;
        [SerializeField] private float clueDisplayDuration = 12f;
        
        [Header("The Devil")]
        [SerializeField] private GhostAI ghost;

        [SerializeField, Min(0.1f)]
        private float devilUprightSeconds = 15f;

        [SerializeField, Min(1f)]
        private float devilSprintMultiplier = 1.25f;

        [SerializeField, Min(0)]
        private int devilBargainThreat = 10;

        [SerializeField, Min(0.1f)]
        private float devilReversedSeconds = 10f;

        [SerializeField, Min(1f)]
        private float devilGhostMultiplier = 1.25f;

        private bool _devilDebtPending;
        private float _devilDebtDueAt;
        
        [Header("Playtesting - Fate Probability")]
        [SerializeField, Range(0f, 100f)]
        private float uprightChancePercent = 50f;

        private bool _ready;
        private bool _spent;
        private float _holdProgress;

        private float _announcementUntil;
        private float _clueUntil;

        private float[] _initialLightIntensities;
        private float[] _savedLightIntensities;
        private bool[] _savedLightEnabled;
        private bool _lightEffectActive;
        private float _lightEffectUntil;
        private readonly System.Random _fateRandom =
            new System.Random();
        public float QHoldProgress01 { get; private set; }

        private void Awake()
        {
            int count = houseLights != null
                ? houseLights.Length : 0;

            _initialLightIntensities = new float[count];
            _savedLightIntensities = new float[count];
            _savedLightEnabled = new bool[count];

            for (int i = 0; i < count; i++)
            {
                if (houseLights[i] != null)
                    _initialLightIntensities[i] =
                        houseLights[i].intensity;
            }

            HideTemporaryHUD();
            RefreshStatus();
        }

        private void OnEnable()
        {
            GameEvents.RunGenerated += OnRunGenerated;
            GameEvents.OfferingAccepted += OnOfferingAccepted;
            GameEvents.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            GameEvents.RunGenerated -= OnRunGenerated;
            GameEvents.OfferingAccepted -= OnOfferingAccepted;
            GameEvents.PhaseChanged -= OnPhaseChanged;

            CancelHold();
            RestoreLights();
        }

        private void OnRunGenerated(RunState run)
        {
            if (run == null || run != GameRunManager.Run)
                return;

            RestoreLights();
            _devilDebtPending = false;
            _ready = false;
            _spent = false;
            _holdProgress = 0f;
            QHoldProgress01 = 0f;

            run.majorOutcome = FateOutcome.Unrolled;

            HideTemporaryHUD();
            RefreshStatus();

            Debug.Log("[MAJOR] Wheel of Fortune: Dormant");
        }

        
        private void OnOfferingAccepted(int omenId)
        {
            RunState run = GameRunManager.Run;

            if (run == null ||
                _ready ||
                _spent ||
                run.ritualProgress < 1 ||
                (run.majorCardID != "WheelOfFortune" &&
                 run.majorCardID != "TheDevil"))
            {
                return;
            }

            _ready = true;
            RefreshStatus();

            Debug.Log(
                "[MAJOR] Selected Major Arcana READY. " +
                "Hold Q to invoke.");
        }


        private void Update()
        {
            UpdateTimers();

            if (!_ready || _spent)
                return;

            RunState run = GameRunManager.Run;

            if (run == null ||
                (run.Phase != RunPhase.Haunting &&
                 run.Phase != RunPhase.Exorcism))
            {
                CancelHold();
                return;
            }

            if (Keyboard.current == null)
            {
                CancelHold();
                return;
            }

            bool sprinting = stamina != null
                ? stamina.IsSprinting
                : playerInputs != null && playerInputs.sprint;

            if (sprinting)
            {
                CancelHold();
                return;
            }

            if (!Keyboard.current.qKey.isPressed)
            {
                CancelHold();
                return;
            }

            _holdProgress += Time.deltaTime;
            QHoldProgress01 = Mathf.Clamp01(
                _holdProgress / invocationHold);

            if (majorCardStatus != null)
            {
                float progress = Mathf.Clamp01(
                    _holdProgress / invocationHold);

                
                majorCardStatus.text =
                    $"{GetSelectedMajorName()} — INVOKING " +
                    $"{progress * 100f:0}%";

            }

            if (_holdProgress >= invocationHold)
                InvokeFate();
        }

        private void CancelHold()
        {
            bool wasHolding = _holdProgress > 0f || QHoldProgress01 > 0f;
            _holdProgress = 0f;
            QHoldProgress01 = 0f;

            if (wasHolding)
                RefreshStatus();
        }

        private void InvokeFate()
        {
            RunState run = GameRunManager.Run;

            if (!_ready || _spent || run == null ||
                run.majorOutcome != FateOutcome.Unrolled)
            {
                return;
            }

            double roll = _fateRandom.NextDouble();
            double uprightProbability = Mathf.Clamp(uprightChancePercent, 0f, 100f) / 100.0;

            
            FateOutcome outcome =
                roll < uprightChancePercent / 100.0
                    ? FateOutcome.Upright
                    : FateOutcome.Reversed;


            Debug.Log(
                $"[MAJOR RNG] Upright Chance: {uprightChancePercent:0.#}% | " +
                $"Reversed Chance: {100f - uprightChancePercent:0.#}% | " +
                $"Roll: {roll:F4} | Outcome: {outcome}"
            );

            run.majorOutcome = outcome;

            _ready = false;
            _spent = true;
            _holdProgress = 0f;
            QHoldProgress01 = 0f;

            RefreshStatus();
            
            if (run.majorCardID == "TheDevil")
            {
                ApplyDevilFate(outcome);

                Debug.Log(
                    $"[MAJOR] The Devil fate resolved: {outcome}");

                return;
            }

            if (outcome == FateOutcome.Upright)
            {
                // Upright ends any active Wrath burst.
                if (threat != null)
                    threat.CancelWrathForFate();

                ApplyLightEffect(
                    true, uprightLightDuration);

                RevealClue();

                ShowAnnouncement(
                    "<size=30><b>UPRIGHT</b></size>\n" +
                    "<size=19><color=#E4C990>" +
                    "The house grants you mercy." +
                    "</color></size>");
            }
            else
            {
                ApplyLightEffect(
                    false, reversedBlackoutDuration);

                SlamSelectedDoors();

                ShowAnnouncement(
                    "<size=30><b>REVERSED</b></size>\n" +
                    "<size=19><color=#D98C8C>" +
                    "The house turns against you." +
                    "</color></size>");
            }

            // Existing GhostAI and GhostThreatManager
            // react to this event.
            GameEvents.RaiseFateResolved(outcome);

            Debug.Log(
                $"[MAJOR] Fate resolved: {outcome}");
        }
        
        private void ApplyDevilFate(FateOutcome outcome)
        {
            if (outcome == FateOutcome.Upright)
            {
                // 15 seconds of unlimited sprint and +25% speed.
                if (stamina != null)
                {
                    stamina.ActivateDevilUpright(
                        devilUprightSeconds,
                        devilSprintMultiplier);
                }

                // The bargain is paid when the power expires.
                _devilDebtPending = true;
                _devilDebtDueAt =
                    Time.time + devilUprightSeconds;

                ShowAnnouncement(
                    "<size=30><b>THE DEVIL — UPRIGHT</b></size>\n" +
                    "<size=19><color=#E4C990>" +
                    "Run now. Pay later." +
                    "</color></size>");
            }
            else
            {
                // Disable stamina regeneration for 10 seconds.
                if (stamina != null)
                {
                    stamina.ActivateDevilReversed(
                        devilReversedSeconds);
                }

                // Ghost receives a temporary speed boost
                // and begins hunting without teleporting.
                if (ghost != null)
                {
                    ghost.ActivateDevilReversed(
                        devilReversedSeconds,
                        devilGhostMultiplier);
                }

                ShowAnnouncement(
                    "<size=30><b>THE DEVIL — REVERSED</b></size>\n" +
                    "<size=19><color=#D98C8C>" +
                    "The chains were never meant to hold him." +
                    "</color></size>");
            }

            // Do not raise the old FateResolved event here.
            // It is reserved for Wheel of Fortune.
        }

        private string GetSelectedMajorName()
        {
            RunState run = GameRunManager.Run;

            return run != null &&
                   run.majorCardID == "TheDevil"
                ? "THE DEVIL"
                : "WHEEL OF FORTUNE";
        }

        private void ApplyLightEffect(
            bool restoreBrightness, float duration)
        {
            RestoreLights();

            if (houseLights == null)
                return;

            for (int i = 0; i < houseLights.Length; i++)
            {
                Light light = houseLights[i];

                if (light == null || light == playerFlashlight)
                    continue;

                _savedLightIntensities[i] = light.intensity;
                _savedLightEnabled[i] = light.enabled;

                if (restoreBrightness)
                {
                    light.enabled = true;
                    light.intensity =
                        _initialLightIntensities[i];
                }
                else
                {
                    light.intensity = 0f;
                    light.enabled = false;
                }
            }

            _lightEffectActive = true;
            _lightEffectUntil = Time.time + duration;
        }

        private void RestoreLights()
        {
            if (!_lightEffectActive || houseLights == null)
                return;

            for (int i = 0; i < houseLights.Length; i++)
            {
                Light light = houseLights[i];

                if (light == null || light == playerFlashlight)
                    continue;

                light.intensity = _savedLightIntensities[i];
                light.enabled = _savedLightEnabled[i];
            }

            _lightEffectActive = false;
        }

        private void SlamSelectedDoors()
        {
            if (doorsToSlam == null || player == null)
                return;

            foreach (DoorInteractable door in doorsToSlam)
            {
                if (door == null)
                    continue;

                // Affect only manually selected doors
                // on roughly the player's floor.
                if (Mathf.Abs(
                    door.transform.position.y -
                    player.position.y) > 2.5f)
                {
                    continue;
                }

                door.SlamFromFate();
            }
        }

        private void RevealClue()
        {
            var candidates = new List<OmenInteractable>();

            if (omens != null)
            {
                foreach (OmenInteractable omen in omens)
                {
                    if (omen != null &&
                        !omen.HasBeenInspected)
                    {
                        candidates.Add(omen);
                    }
                }
            }

            if (candidates.Count > 0)
            {
                OmenInteractable selected = candidates[
                    UnityEngine.Random.Range(
                        0, candidates.Count)];

                string roomName = FindOmenRoom(
                    selected.OmenId);

                
                ShowClue(
                    "<size=14><color=#CBB17B>✦ FORTUNE'S VISION</color></size>\n" +
                    $"<size=29><b>{roomName}</b></size>\n" +
                    "<size=15><color=#B5AAA0>An uninspected omen awaits.</color></size>");


                return;
            }

            // All omens inspected: reveal the key's room.
            RunState run = GameRunManager.Run;

            if (run == null || keyContainers == null ||
                keyContainers.Containers == null)
            {
                Debug.LogWarning(
                    "[MAJOR] KeyContainerSet not assigned.");
                return;
            }

            foreach (KeyContainerEntry entry
                     in keyContainers.Containers)
            {
                if (entry != null &&
                    entry.containerId == run.keyContainerID)
                {
                    
                    ShowClue(
                        "<size=14><color=#CBB17B>✦ FORTUNE'S VISION</color></size>\n" +
                        $"<size=29><b>{entry.roomId}</b></size>\n" +
                        "<size=15><color=#B5AAA0>The escape key lies somewhere here.</color></size>");


                    return;
                }
            }

            Debug.LogWarning(
                "[MAJOR] Key room could not be resolved.");
        }

        private string FindOmenRoom(int omenId)
        {
            if (omenDefinitions != null)
            {
                foreach (OmenArchetype definition
                         in omenDefinitions)
                {
                    if (definition != null &&
                        definition.OmenId == omenId)
                    {
                        return definition.RoomId;
                    }
                }
            }

            Debug.LogWarning(
                $"[MAJOR] No room definition for omen {omenId}");

            return "Unknown room";
        }

        private void ShowAnnouncement(string message)
        {
            if (fateAnnouncement == null)
                return;

            fateAnnouncement.text = message;
            fateAnnouncement.gameObject.SetActive(true);
            _announcementUntil = Time.time + 4f;
        }

        
        private void ShowClue(string message)
        {
            if (fateClue == null)
                return;

            fateClue.text = message;

            GameObject panel =
                fateClue.transform.parent.gameObject;

            fateClue.gameObject.SetActive(true);
            panel.SetActive(true);

            _clueUntil = Time.time + clueDisplayDuration;
        }


        private void UpdateTimers()
        {
            
            if (_devilDebtPending &&
                Time.time >= _devilDebtDueAt)
            {
                _devilDebtPending = false;

                if (threat != null)
                {
                    threat.ApplyDevilBargainCost(
                        devilBargainThreat);
                }
            }

            if (_lightEffectActive &&
                Time.time >= _lightEffectUntil)
            {
                RestoreLights();
            }

            if (fateAnnouncement != null &&
                fateAnnouncement.gameObject.activeSelf &&
                Time.time >= _announcementUntil)
            {
                fateAnnouncement.gameObject.SetActive(false);
            }

            
            if (fateClue != null)
            {
                GameObject panel =
                    fateClue.transform.parent.gameObject;

                if (panel.activeSelf &&
                    Time.time >= _clueUntil)
                {
                    panel.SetActive(false);
                }
            }

        }

        
        private void RefreshStatus()
        {
            if (majorCardStatus == null)
                return;

            string name = GetSelectedMajorName();

            majorCardStatus.text = _spent
                ? $"{name} — SPENT"
                : _ready
                    ? $"{name} — HOLD Q"
                    : $"{name} — DORMANT";
        }


        private void HideTemporaryHUD()
        {
            if (fateAnnouncement != null)
                fateAnnouncement.gameObject.SetActive(false);

            if (fateClue != null)
                fateClue.transform.parent.gameObject.SetActive(false);
        }

        private void OnPhaseChanged(RunPhase phase)
        {
            if (phase == RunPhase.Ending ||
                phase == RunPhase.CardSelect)
            {
                CancelHold();
                RestoreLights();
                HideTemporaryHUD();
                _devilDebtPending = false;
            }
        }

#if UNITY_EDITOR

        [ContextMenu("DEBUG/Print Major Status")]
        private void DebugPrintStatus()
        {
            RunState run = GameRunManager.Run;

            if (!Application.isPlaying || run == null)
                return;

            Debug.Log(
                $"[MAJOR] Ready={_ready}, " +
                $"Spent={_spent}, " +
                $"Outcome={run.majorOutcome}");
        }

#endif
    }
}
