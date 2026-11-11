using System;
using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    public class RitualAltar : MonoBehaviour
    {
        [Header("Scene References")] 
        [SerializeField] private RitualAltarSlot[] slots = new RitualAltarSlot[3];
        [SerializeField] private OmenCollectionBuffer inventory;
        private readonly HashSet<int> _rejectedIds = new HashSet<int>();
        private int _wrongStreak;

        public bool IsActive => GameRunManager.Run != null && GameRunManager.Run.Phase == RunPhase.Haunting;

        private void OnEnable()
        {
            GameEvents.RunGenerated += ResetAltar;
            GameEvents.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            GameEvents.RunGenerated -= ResetAltar;
            GameEvents.PhaseChanged -= OnPhaseChanged;
        }

        private void Start()
        {
            UpdateSealedStates();
        }
        
        private void OnPhaseChanged(RunPhase phase)
        {
            UpdateSealedStates();
        }

        private void UpdateSealedStates()
        {
            foreach (RitualAltarSlot slot in slots)
            {
                if (slot != null)
                {
                    slot.SetSealed(!IsActive);
                }
            }
        }

        private void ResetAltar(RunState run)
        {
            foreach (RitualAltarSlot slot in slots)
            {
                if (slot == null)
                {
                    continue;
                }

                if (slot.Item != null)
                {
                    slot.Item.ReturnToOrigin();
                }

                slot.ResetSlot();
            }
            _rejectedIds.Clear();
            _wrongStreak = 0;

            if (run != null)
            {
                run.offeringsSubmitted = 0;
                run.ritualProgress = 0;
                run.uniqueWrongOfferings = 0;
            }
            UpdateSealedStates();
        }

        public bool CanInteract(RitualAltarSlot slot, int inventorySlot)
        {
            if (!IsActive || slot == null || slot.Altar != this)
            {
                return false;
            }

            if (slot.State == AltarSlotState.Rejected)
            {
                return true;
            }

            return slot.State == AltarSlotState.Empty && inventory != null && inventory.GetSlot(inventorySlot) != null;
        }
        
        public string GetPrompt(RitualAltarSlot slot, int inventorySlot)
        {
            if (slot == null || slot.Altar != this)
                return "";

            if (!IsActive)
            {
                return GameRunManager.Run != null && GameRunManager.Run.Phase == RunPhase.Preparation
                    ? "The circle sleeps"
                    : "";
            }

            switch (slot.State)
            {
                case AltarSlotState.Accepted:
                    return GameRunManager.Run.ritualProgress == 3
                        ? "Ritual ready - exorcism unlocked"
                        : "Offering accepted - locked";

                case AltarSlotState.Rejected:
                    return "Hold E (1s) - Remove rejected offering";

                case AltarSlotState.Empty:
                    OmenInteractable item =
                        inventory != null
                            ? inventory.GetSlot(inventorySlot)
                            : null;

                    return item == null
                        ? "Select an item: Tab, then 1-4"
                        : $"Hold E - Offer {item.Description}";

                default:
                    return "The circle sleeps";
            }
        }
        
        public bool TrySubmit(
            RitualAltarSlot slot,
            int inventorySlot)
        {
            RunState run = GameRunManager.Run;

            if (!CanInteract(slot, inventorySlot) ||
                slot.State != AltarSlotState.Empty ||
                slot.OfferingAnchor == null ||
                run == null ||
                run.validOmenIds == null)
            {
                return false;
            }

            OmenInteractable item =
                inventory.GetSlot(inventorySlot);

            if (item == null ||
                !item.PlacedOnAltar(slot.OfferingAnchor))
            {
                return false;
            }

            if (!inventory.TryTakeForOffering(
                    inventorySlot, out OmenInteractable taken))
            {
                item.ReturnAltarItemToInventory();
                return false;
            }

            bool correct =
                Array.IndexOf(run.validOmenIds, taken.OmenId) >= 0;

            slot.SetOffering(taken, correct);
            run.offeringsSubmitted++;

            if (correct)
            {
                run.ritualProgress =
                    Mathf.Min(3, run.ritualProgress + 1);

                _wrongStreak = 0;

                Debug.Log(
                    $"[ALTAR] ACCEPTED omen {taken.OmenId} | " +
                    $"Progress {run.ritualProgress}/3 | " +
                    "+6 Threat event");

                GameEvents.RaiseOfferingAccepted(taken.OmenId);

                if (run.ritualProgress == 3)
                {
                    Debug.Log("[ALTAR] RITUAL READY");

                    GameEvents.RaiseRitualReady();
                }
            }
            else
            {
                _wrongStreak = Mathf.Min(3, _wrongStreak + 1);

                bool firstTime = _rejectedIds.Add(taken.OmenId);

                if (firstTime)
                    run.uniqueWrongOfferings++;

                Debug.Log(
                    $"[ALTAR] REJECTED omen {taken.OmenId} | " +
                    $"First rejection: {firstTime} | " +
                    $"Wrath tier: {_wrongStreak} | " +
                    (firstTime
                        ? "+15 Threat event"
                        : "No additional persistent Threat"));

                GameEvents.RaiseOfferingRejected(
                    taken.OmenId,
                    firstTime,
                    _wrongStreak);
            }

            return true;
        }
        
        public bool TryRemoveRejected(
            RitualAltarSlot slot,
            Vector3 dropPosition)
        {
            if (!IsActive || slot == null ||
                slot.Altar != this ||
                slot.State != AltarSlotState.Rejected)
            {
                return false;
            }

            OmenInteractable item = slot.Item;

            if (item == null ||
                !item.ReturnAltarItemToInventory())
            {
                return false;
            }

            bool stored = inventory != null &&
                          inventory.TryRestoreRejected(item);

            if (!stored && !item.DropAt(dropPosition))
                return false;

            slot.ClearRejected();

            Debug.Log(
                $"[ALTAR] Removed rejected omen {item.OmenId}. " +
                (stored ? "Returned to inventory." :
                    "Dropped near player."));

            return true;
        }
    }
}