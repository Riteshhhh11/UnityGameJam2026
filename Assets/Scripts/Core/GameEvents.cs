using UnityEngine;
using System;
using LuckyNumber;

namespace LuckyNumber
{
    public static class GameEvents
    {
        public static event Action <RunPhase> PhaseChanged;
        public static event Action <RunState> RunGenerated;
        public static event Action <RunState> CardsChosen;
        public static event Action <RunEnding> RunEnded;
        public static event Action <GhostState> GhostStateChanged;
        public static event Action <Vector3, float> NoiseEmitted;
        public static event Action <int> OmenSensed;
        public static event Action <int> OmenFirstInspected;
        public static event Action <int> ItemCollected;
        public static event Action <int> OfferingAccepted;
        public static event Action <bool> InspectionViewChanged;
        public static event Action <int, bool, int> OfferingRejected;
        public static event Action <int, int, ThreatSource> ThreatChanged;
        public static event Action<int> WrathStarted;
        public static event Action<FateOutcome> FateResolved;


        public static event Action PreparationWarning;
        public static event Action GhostAwakened;
        public static event Action InactivityCheckDue;
        public static event Action TimeCreepTick;
        public static event Action InventoryChanged;
        public static event Action PlayerCaught;
        public static event Action ExorcismComplete;
        public static event Action EscapeComplete;
        public static event Action RitualReady;
        public static event Action WrathEnded;


        
        public static void RaisePhaseChanged(RunPhase phase) => PhaseChanged?.Invoke(phase);
        public static void RaiseRunGenerated(RunState state) => RunGenerated?.Invoke(state);
        public static void RaiseRunEnded(RunEnding ending) => RunEnded?.Invoke(ending);
        public static void RaisePreparationWarning() => PreparationWarning?.Invoke();
        public static void RaiseGhostAwakened()=> GhostAwakened?.Invoke();
        public static void RaiseInactivityCheckDue() => InactivityCheckDue?.Invoke();
        public static void RaiseTimeCreepTick() => TimeCreepTick?.Invoke();
        public static void RaiseInspectionViewChanged(bool isOpen) => InspectionViewChanged?.Invoke(isOpen);
        public static void RaisePlayerCaught() => PlayerCaught?.Invoke();
        public static void RaiseExorcismComplete() => ExorcismComplete?.Invoke();
        public static void RaiseEscapeComplete() => EscapeComplete?.Invoke();
        public static void RaiseCardsChosen(RunState state) => CardsChosen?.Invoke(state);
        public static void RaiseOmenSensed(int id) => OmenSensed?.Invoke(id);
        public static void RaiseOmenFirstInspected(int id) => OmenFirstInspected?.Invoke(id);
        public static void RaiseItemCollected(int id) => ItemCollected?.Invoke(id);
        public static void RaiseInventoryChanged() => InventoryChanged?.Invoke();
        public static void RaiseOfferingAccepted(int omenId) => OfferingAccepted?.Invoke(omenId);
        public static void RaiseOfferingRejected(int omenId, bool firstTime, int streak) => OfferingRejected?.Invoke(omenId, firstTime, streak);
        public static void RaiseRitualReady()=> RitualReady?.Invoke();

        public static void RaiseThreatChanged(int total, int delta, ThreatSource source) => ThreatChanged?.Invoke(total, delta, source);
        public static void RaiseWrathStarted(int tier) => WrathStarted?.Invoke(tier);
        public static void RaiseWrathEnded() => WrathEnded?.Invoke();
        public static void RaiseFateResolved(FateOutcome outcome) => FateResolved?.Invoke(outcome);
        public static void RaiseGhostStateChanged(GhostState state) => GhostStateChanged?.Invoke(state);
        public static void RaiseNoiseEmitted(Vector3 position, float radius) => NoiseEmitted?.Invoke(position, radius);
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetEvents()
        {
            PhaseChanged = null;
            RunGenerated = null;
            RunEnded = null;
            
            PreparationWarning = null;
            GhostAwakened = null;
            InactivityCheckDue = null;
            TimeCreepTick = null;
            
            InspectionViewChanged = null;
            
            PlayerCaught = null;
            ExorcismComplete = null;
            EscapeComplete = null;
            OmenSensed = null;
            OmenFirstInspected = null;
            ItemCollected = null;
            
            CardsChosen = null;
            InventoryChanged = null;
            
            OfferingAccepted = null;
            OfferingRejected = null;
            RitualReady = null;
            
            ThreatChanged = null;
            WrathStarted = null;
            WrathEnded = null;
            FateResolved = null;
            
            GhostStateChanged = null;
            NoiseEmitted = null;
            
        }
    }
}

