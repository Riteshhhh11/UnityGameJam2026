using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    public class OmenCollectionBuffer : MonoBehaviour
    {
        private const int Capacity = 4;

        private readonly List<OmenInteractable> _items =
            new List<OmenInteractable>();

        public int Count => _items.Count;
        public bool IsFull => _items.Count >= Capacity;

        public bool TryCollect(OmenInteractable omen)
        {
            RunState run = GameRunManager.Run;

            if (run == null || omen == null ||
                omen.State != OmenState.Inspecting)
            {
                return false;
            }

            if (_items.Contains(omen))
            {
                return false;
            }
            
            if (IsFull)
            {
                Debug.Log(
                    "[COLLECTION] Four slots full.");
                return false;
            }
            _items.Add(omen);
            run.collectedOmenIds.Add(omen.OmenId);

            omen.MarkCollected();

            GameEvents.RaiseItemCollected(omen.OmenId);

            Debug.Log(
                $"[COLLECTION] Collected omen {omen.OmenId}. " +
                $"Slots: {_items.Count}/{Capacity}");
            return true;
        }
#if UNITY_EDITOR

        [ContextMenu("DEBUG/Return All Items to Origins")]
        private void DebugReturnItems()
        {
            if (!Application.isPlaying)
                return;

            foreach (OmenInteractable omen in _items)
            {
                if (omen != null)
                    omen.ReturnToOrigin();
            }

            _items.Clear();

            if (GameRunManager.Run != null)
                GameRunManager.Run.collectedOmenIds.Clear();

            Debug.Log(
                "[COLLECTION] All collected items returned.");
        }
#endif
    }
}