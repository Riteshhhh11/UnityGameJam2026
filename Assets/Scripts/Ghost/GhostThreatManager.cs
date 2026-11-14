using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LuckyNumber
{
    public enum ThreatSource
    {
        RunStart,
        FirstInspection,
        CorrectOffering,
        WrongOffering,
        Inactivity,
        TimeCreep,
        ReversedFate,
        DevilBargain
    }

    public class GhostThreatManager : MonoBehaviour
    {
        [Header("Threat Settings")]
        [SerializeField] private int startingThreat = 10;
        [SerializeField] private int inspectionCost = 5;
        [SerializeField] private int correctOfferingCost = 6;
        [SerializeField] private int wrongOfferingCost = 15;
        [SerializeField] private int inactivityCost = 20;
        [SerializeField] private int timeCreepCost = 1;
        [SerializeField] private int reversedFateCost = 10;

        [Header("Wrath")] 
        [SerializeField] private float wrathDuration = 25f;

        public int Threat { get; private set; } = 10;
        public float NormalizedThreat => Mathf.Clamp01(Threat / 100f);
        public bool IsWrathActive => _wrathRemaining > 0f;
        public int WrathTier => _wrathTier;
        
        public float WrathTimeRemaining => Mathf.Max(0f, _wrathRemaining);
        
        private int _wrathTier;
        private float _wrathRemaining;

        private bool _inactivityCharged;
        private bool _reversedFateCharged;

        private readonly HashSet<int> _inspectedIds = new HashSet<int>();
        private readonly HashSet<int> _acceptedIds = new HashSet<int>();
        private readonly HashSet<int> _chargedWrongIds = new HashSet<int>();
        
        //values for ghost AI
        public float PatrolSpeed => Mathf.Lerp(2.8f, 4f, NormalizedThreat);
        public float ChaseSpeed => Mathf.Lerp(3.8f, 4.8f, NormalizedThreat);
        public float VisionRange => Mathf.Lerp(10f,18f, NormalizedThreat);
        public float WalkHearingRange => Mathf.Lerp(3f, 6f, NormalizedThreat);
        public float SprintHearingRange => Mathf.Lerp(9f, 15f, NormalizedThreat);
        public float SearchDuration => Mathf.Lerp(12f, 35f, NormalizedThreat);
        public float HidingCheckChance => Mathf.Lerp(0.1f, 0.5f, NormalizedThreat);

        public float HuntInterval => Mathf.Max(15f, 75f, 45f * NormalizedThreat);

        public float EffectiveChaseSpeed
        {
            get
            {
                if (!IsWrathActive)
                {
                    return ChaseSpeed;
                }
                float multiplier = GetWrathMultiplier(_wrathTier);
                return Mathf.Min(5.4f, Mathf.Max(ChaseSpeed, 1.8f * multiplier));
            }
        }

        private void OnEnable()
        {
            GameEvents.RunGenerated += ResetForRun;
            GameEvents.OmenFirstInspected += OnFirstInspection;
            GameEvents.OfferingAccepted += OnOfferingAccepted;
            GameEvents.OfferingRejected += OnOfferingRejected;
            GameEvents.InactivityCheckDue += OnInactivityCheck;
            GameEvents.TimeCreepTick += OnTimeCreep;
            GameEvents.FateResolved += OnFateResolved;
            GameEvents.PhaseChanged += OnPhaseChanged;
        }
        
        private void OnDisable()
        {
            GameEvents.RunGenerated -= ResetForRun;
            GameEvents.OmenFirstInspected-= OnFirstInspection;
            GameEvents.OfferingAccepted -= OnOfferingAccepted;
            GameEvents.OfferingRejected -= OnOfferingRejected;
            GameEvents.InactivityCheckDue -= OnInactivityCheck;
            GameEvents.TimeCreepTick -= OnTimeCreep;
            GameEvents.FateResolved -= OnFateResolved;
            GameEvents.PhaseChanged -= OnPhaseChanged;
        }

        private void ResetForRun(RunState run)
        {
            if (run == null)
            {
                return;
            }

            Threat = startingThreat;
            
            _wrathRemaining = 0f;
            _wrathTier = 0;

            _inactivityCharged = false;
            _reversedFateCharged = false;
            
            _inspectedIds.Clear();
            _acceptedIds.Clear();
            _chargedWrongIds.Clear();
            
            GameEvents.RaiseThreatChanged(Threat, 0, ThreatSource.RunStart);
            Debug.Log(
                $"[THREAT] New run. Starting Threat: {Threat}");
        }

        private bool IsGameplayPhase()
        {
            RunState run = GameRunManager.Run;
            return run != null && (run.Phase == RunPhase.Preparation ||
                                   run.Phase == RunPhase.Haunting ||
                                   run.Phase == RunPhase.Exorcism);
        }

        private void AddThreat(int amount, ThreatSource source)
        {
            if(!IsGameplayPhase() || amount <= 0)
            {
                return;
            }

            Threat += amount;
            
            GameEvents.RaiseThreatChanged(Threat, amount, source);
            Debug.Log(
                $"[THREAT] +{amount} | " +
                $"Source: {source} | Total: {Threat}");
        }

        private void OnFirstInspection(int omenId)
        {
            if (!IsGameplayPhase())
            {
                return;
            }

            if (!_inspectedIds.Add(omenId))
            {
                return;
            }
            AddThreat(inspectionCost, ThreatSource.FirstInspection);
        }

        private void OnOfferingAccepted(int omenId)
        {
            if (!IsGameplayPhase())
            {
                return;
            }

            if (!_acceptedIds.Add(omenId))
            {
                return;
            }
            AddThreat(correctOfferingCost, ThreatSource.CorrectOffering);
        }
        
        private void OnOfferingRejected(int omenId, bool firstTime, int streak)
        {
            if (!IsGameplayPhase())
            {
                return;
            }

            if (firstTime && _chargedWrongIds.Add(omenId))
            {
                AddThreat(wrongOfferingCost, ThreatSource.WrongOffering);
            }

            StartWrath(streak);
        }

        private void StartWrath(int streak)
        {
            RunState run = GameRunManager.Run;

            if (run == null || run.Phase != RunPhase.Haunting)
            {
                return;
            }
            _wrathTier = Mathf.Clamp(streak, 1, 3);
            _wrathRemaining = wrathDuration;
            
            GameEvents.RaiseWrathStarted(_wrathTier);
            
            Debug.Log(
                $"[WRATH] Started | " +
                $"Tier: {_wrathTier} | " +
                $"Duration: {_wrathRemaining:0.0}s | " +
                $"Chase speed: {EffectiveChaseSpeed:0.00}");
        }

        public static float GetWrathMultiplier(int tier)
        {
            switch (tier)
            {
                case 1:
                    return 4f / 3f;
                case 2:
                    return 2f;
                case 3:
                    return 3f;
                default:
                    return 1f;
            }
        }
        
        private void OnInactivityCheck()
        {
            if (_inactivityCharged || !IsGameplayPhase())
            {
                return;
            }
            _inactivityCharged = true;
            AddThreat(inactivityCost, ThreatSource.Inactivity);
        }

        private void OnTimeCreep()
        {
            AddThreat(timeCreepCost, ThreatSource.TimeCreep);
        }
        
        public void ApplyDevilBargainCost(int amount)
        {
            AddThreat(
                Mathf.Max(0, amount),
                ThreatSource.DevilBargain);
        }

        
        private void OnFateResolved(FateOutcome outcome)
        {
            RunState run = GameRunManager.Run;

            if (run == null ||
                run.majorCardID != "WheelOfFortune" ||
                outcome != FateOutcome.Reversed ||
                _reversedFateCharged ||
                !IsGameplayPhase())
            {
                return;
            }

            _reversedFateCharged = true;

            AddThreat(
                reversedFateCost,
                ThreatSource.ReversedFate);
        }


        private void OnPhaseChanged(RunPhase phase)
        {
            if (phase == RunPhase.Ending ||
                phase == RunPhase.CardSelect)
            {
                EndWrath();
            }
        }

        private void Update()
        {
            RunState run = GameRunManager.Run;
            if (run == null ||
                (run.Phase != RunPhase.Haunting &&
                 run.Phase != RunPhase.Exorcism) ||
                !IsWrathActive)
            {
                return;
            }

            _wrathRemaining -= Time.deltaTime;
            if(_wrathRemaining <= 0f)
            {
                EndWrath();
            }
        }

        private void EndWrath()
        {
            if(!IsWrathActive && _wrathTier == 0)
            {
                return; 
            }
            
            _wrathRemaining = 0f;
            _wrathTier = 0;
            
            GameEvents.RaiseWrathEnded();
            Debug.Log(
                "[WRATH] Ended. Normal chase speed restored.");
        }
        public void CancelWrathForFate()
        {
            EndWrath();
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [ContextMenu("DEBUG/Print Threat Status")]
        private void DebugPrintStatus()
        {
            if (!Application.isPlaying)
                return;

            Debug.Log(
                $"[THREAT DEBUG] T={Threat} | " +
                $"Normalized={NormalizedThreat:0.00} | " +
                $"Patrol={PatrolSpeed:0.00} | " +
                $"Chase={ChaseSpeed:0.00} | " +
                $"EffectiveChase={EffectiveChaseSpeed:0.00} | " +
                $"Vision={VisionRange:0.0} | " +
                $"HuntInterval={HuntInterval:0.0}s | " +
                $"WrathTier={WrathTier} | " +
                $"WrathRemaining={WrathTimeRemaining:0.0}s");
        }

        private bool _showDebug;

        private void LateUpdate()
        {
            if (Keyboard.current != null &&
                Keyboard.current.f1Key.wasPressedThisFrame)
            {
                _showDebug = !_showDebug;
            }
        }

        private void OnGUI()
        {
            if (!_showDebug)
                return;

            GUILayout.BeginArea(
                new Rect(15, 15, 360, 210),
                GUI.skin.box);

            GUILayout.Label(
                $"THREAT DEBUG  |  T = {Threat}");

            GUILayout.Label(
                $"Threat normalised: {NormalizedThreat:0.00}");

            GUILayout.Label(
                $"Patrol: {PatrolSpeed:0.00} m/s  |  " +
                $"Chase: {ChaseSpeed:0.00} m/s");

            GUILayout.Label(
                $"Vision: {VisionRange:0.0} m  |  " +
                $"Hunt interval: {HuntInterval:0.0} s");

            GUILayout.Label(
                $"Wrath: Tier {WrathTier}  |  " +
                $"{WrathTimeRemaining:0.0} s left");

            GUILayout.Label(
                $"Effective chase: " +
                $"{EffectiveChaseSpeed:0.00} m/s");

            GUILayout.EndArea();
        }

#endif
    }
}