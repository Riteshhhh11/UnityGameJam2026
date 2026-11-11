
using UnityEngine;

namespace LuckyNumber
{
    public enum AltarSlotState
    {
        Sealed,
        Empty,
        Accepted,
        Rejected
    }

    public class RitualAltarSlot : MonoBehaviour
    {
        [SerializeField] private RitualAltar altar;
        [SerializeField] private Transform offeringAnchor;

        [Header("Optional Scene Visuals")]
        [SerializeField] private GameObject acceptedVisual;
        [SerializeField] private GameObject rejectedVisual;

        public RitualAltar Altar => altar;
        public Transform OfferingAnchor => offeringAnchor;
        public AltarSlotState State { get; private set; }
        public OmenInteractable Item { get; private set; }

        private void Awake()
        {
            if (altar == null)
                altar = GetComponentInParent<RitualAltar>();

            ResetSlot();
        }

        public void ResetSlot()
        {
            Item = null;
            State = AltarSlotState.Sealed;
            RefreshVisuals();
        }

        public void SetSealed(bool sealedState)
        {
            if (Item != null)
                return;

            State = sealedState
                ? AltarSlotState.Sealed
                : AltarSlotState.Empty;

            RefreshVisuals();
        }

        public void SetOffering(
            OmenInteractable item,
            bool accepted)
        {
            Item = item;

            State = accepted
                ? AltarSlotState.Accepted
                : AltarSlotState.Rejected;

            RefreshVisuals();
        }

        public void ClearRejected()
        {
            if (State != AltarSlotState.Rejected)
                return;

            Item = null;
            State = AltarSlotState.Empty;

            RefreshVisuals();
        }

        private void RefreshVisuals()
        {
            if (acceptedVisual != null)
                acceptedVisual.SetActive(
                    State == AltarSlotState.Accepted);

            if (rejectedVisual != null)
                rejectedVisual.SetActive(
                    State == AltarSlotState.Rejected);
        }
    }
}
