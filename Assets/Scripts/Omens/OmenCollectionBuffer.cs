using System;
using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    public class OmenCollectionBuffer : MonoBehaviour
    {
        private const int Capacity = 4;
        
        private readonly OmenInteractable[] _slots =
            new OmenInteractable[Capacity];

        public int slotCount => Capacity;

        public int Count
        {
            get
            {
                int count = 0;
                foreach (var item in _slots)
                {
                    if (item != null)
                    {
                        count++;
                    }
                }
                return count;
            }
        }
        public bool IsFull => Count >= Capacity;
        
        public OmenInteractable GetSlot(int index)
        {
            if (index < 0 || index >= Capacity)
            {
                return null;
            }
            return _slots[index];
        }

        private void OnEnable()
        {
            GameEvents.RunGenerated += ResetInventory;
        }

        private void OnDisable()
        {
            GameEvents.RunGenerated -= ResetInventory;
        }
        
        private void ResetInventory(RunState run)
        {
            if (run == null)
            {
                return;
            }
            for(int i = 0; i < Capacity; i++)
            {
                _slots[i] = null;
            }

            if (run.collectedOmenIds == null)
            {
                run.collectedOmenIds = new List<int>();
            }
            else
            {
                run.collectedOmenIds.Clear();
            }
            GameEvents.RaiseInventoryChanged();
        }
        
        private bool Contains(OmenInteractable omen)
        {
            foreach (var item in _slots)
            {
                if (item == omen)
                {
                    return true;
                }
            }
            return false;
        }

        public bool TryCollect(OmenInteractable omen)
        {
            RunState run = GameRunManager.Run;

            if (run == null || omen == null ||
                omen.State != OmenState.Inspecting ||
                Contains(omen))
            {
                return false;
            }

            for (int i = 0; i < Capacity; i++)
            {
                if (_slots[i] != null)
                {
                    continue;
                }
                _slots[i] = omen;
                run.collectedOmenIds.Add(omen.OmenId);
                
                omen.MarkCollected();
                
                GameEvents.RaiseItemCollected(omen.OmenId);
                GameEvents.RaiseInventoryChanged();
                
                Debug.Log(
                    $"[INVENTORY] Collected {omen.OmenId} " +
                    $"in slot {i + 1}. ({Count}/4)");
                return true;    
            }
            Debug.Log("[INVENTORY] Full. Choose a slot to swap.");
            return false;
        }
        public bool TryDropSlot(int slotIndex, Vector3 position)
        {
            RunState run = GameRunManager.Run;
            OmenInteractable omen = GetSlot(slotIndex);
                
            if(run == null || omen == null)
            {
                return false;
            }

            if (!omen.DropAt(position))
            {
                return false;
            }
            _slots[slotIndex] = null;
            run.collectedOmenIds.Remove(omen.OmenId);
            GameEvents.RaiseInventoryChanged();
            Debug.Log(
                $"[INVENTORY] Dropped {omen.OmenId} " +
                $"from slot {slotIndex + 1}");

            return true;
        }

        public bool TrySwapAndCollect(int slotIndex, OmenInteractable incoming, Vector3 dropPos)
        {
            RunState run = GameRunManager.Run;
            OmenInteractable outgoing = GetSlot(slotIndex);

            if (run == null || incoming == null || incoming.State != OmenState.Inspecting ||
                outgoing == null || Contains(incoming))
            {
                return false;
            }
            
            if(!outgoing.DropAt(dropPos))
            {
                return false;
            }
            
            run.collectedOmenIds.Remove(outgoing.OmenId);
            _slots[slotIndex] = incoming;
            run.collectedOmenIds.Add(incoming.OmenId);
            
            incoming.MarkCollected();
            
            GameEvents.RaiseItemCollected(incoming.OmenId);
            GameEvents.RaiseInventoryChanged();
            
            Debug.Log(
                $"[INVENTORY] Swapped omen {outgoing.OmenId} " +
                $"for omen {incoming.OmenId} " +
                $"in slot {slotIndex + 1}");

            return true;
        }

        public bool TryTakeForOffering(int slotIndex, out OmenInteractable item)
        {
            item = GetSlot(slotIndex);
            RunState run = GameRunManager.Run;

            if (run == null || item == null || !item.IsCollected)
            {
                item = null;
                return false;
            }

            _slots[slotIndex] = null;
            run.collectedOmenIds.Remove(item.OmenId);
            
            GameEvents.RaiseInventoryChanged();
            return true;
        }

        public bool TryRestoreRejected(OmenInteractable item)
        {
            RunState run = GameRunManager.Run;

            if (run == null || item == null || !item.IsCollected || Contains(item))
            {
                return false;
            }

            for (int i = 0; i < Capacity; i++)
            {
                if (_slots[i] != null)
                {
                    continue;
                }
                _slots[i] = item;
                run.collectedOmenIds.Add(item.OmenId);
                GameEvents.RaiseInventoryChanged();
                Debug.Log(
                    $"[INVENTORY] Recovered omen " +
                    $"{item.OmenId} in slot {i + 1}");
                return true;
            }
            return false;
        }
#if UNITY_EDITOR

        [ContextMenu("DEBUG/Print Inventory")]
        private void DebugPrintInventory()
        {
            for(int i = 0; i < Capacity; i++)
            {
                OmenInteractable item = _slots[i];

                Debug.Log(
                    $"[INVENTORY] Slot {i + 1}: " +
                    (item == null ? "Empty" : item.Description));
            }
        }

        [ContextMenu("DEBUG/Return All Items to Origins")]
        private void DebugReturnItems()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            foreach (OmenInteractable item in _slots)
            {
                if (item != null)
                {
                    item.ReturnToOrigin();
                }

                for (int i = 0; i < Capacity; i++)
                {
                    _slots[i] = null;
                }
                
                if(GameRunManager .Run != null)
                {
                    GameRunManager.Run.collectedOmenIds.Clear();
                }
                GameEvents.RaiseInventoryChanged();
                Debug.Log("[INVENTORY] Items returned to origins.");
            }
        }
#endif
    }
}