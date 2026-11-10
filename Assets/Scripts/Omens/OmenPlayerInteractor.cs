using System.Collections.Generic;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
namespace LuckyNumber
{
    public class OmenPlayerInteractor : MonoBehaviour
    {
        [Header("Player References")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private StarterAssetsInputs starterInput;
        [SerializeField] private OmenCollectionBuffer collection;

        [Header("HUD")] 
        [SerializeField] private TMP_Text interactionPrompt;
        [SerializeField] private TMP_Text inspectionDescription;
        [SerializeField] private CanvasGroup minorCardGlow;

        [Header("Interaction")] 
        [SerializeField] private float inspectionHoldSeconds = 0.6f; 
        [SerializeField] private float rayDistance = 3f;
        [SerializeField] private float leaveDistance = 1.5f;
        
        [Header("Inventory")]
        [SerializeField] private InventoryHUD inventoryHUD;
        [SerializeField] private LayerMask dropGroundMask = ~0;
        [SerializeField] private float dropDistance = 1.2f;
        [SerializeField] private float dropHeight = 0.15f;

        private bool _inventoryOpen;
        private bool _inspectingHeld;
        private bool _swapPending;
        private int _selectedSlot;

        private readonly HashSet<OmenInteractable> _nearby = new HashSet<OmenInteractable>();

        private OmenInteractable _focused;
        private OmenInteractable _inspecting;

        private float _holdProgress;
        private float _zoom;
        private float _glowValue;

        private Vector3 _inspectionStartposition;
        private bool _previousLookEnabled;

        private void Awake()
        {
            if (starterInput == null)
            {
                starterInput = GetComponent<StarterAssetsInputs>();
            }

            if (collection == null)
            {
                collection = GetComponent<OmenCollectionBuffer>();
            }
        }

        private void Start()
        {
            if (interactionPrompt != null)
            {
                interactionPrompt.text = "";
            }

            if (inspectionDescription != null)
            {
                inspectionDescription.text = "";
            }
            if(minorCardGlow != null)
            {
                minorCardGlow.alpha = 0f;
            }
        }

        private void OnEnable()
        {
            GameEvents.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            GameEvents.PhaseChanged -= OnPhaseChanged;
        }
        
        public void UnregisterNearbyOmen(OmenInteractable omen)
        {
            _nearby.Remove(omen);
        }
        
        public void RegisterNearbyOmen(OmenInteractable omen)
        {
            if (omen != null)
            {
                _nearby.Add(omen);
            }
        }

        private bool IsGameplayPhase()
        {
            RunState run = GameRunManager.Run;

            return run != null && (run.Phase == RunPhase.Preparation ||
                                   run.Phase == RunPhase.Haunting);
        }

        private void Update()
        {
            if (!IsGameplayPhase())
            {
                return;
            }

            if (_inspecting != null)
            {
                UpdateInspection();
                return;
            }
            
            if(Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            {
                ToggleInventory();
                return;
            }

            UpdateCardGlow();
            if (_inventoryOpen)
            {
                UpdateInventoryInput();
                return;
            }
            UpdateFocus();
            UpdateInspectHold();
        }
        
        private void ToggleInventory()
        {
            _inventoryOpen = !_inventoryOpen;
            _holdProgress = 0f;
            _focused = null;

            if (inventoryHUD != null)
            {
                inventoryHUD.SetOpen(_inventoryOpen);
                inventoryHUD.SelectSlot(_selectedSlot);
            }

            if (_inventoryOpen)
            {
                ShowInventoryPrompt();
            }
            else
            {
                SetPrompt("");
            }
        }

        private void ShowInventoryPrompt()
        {
            SetPrompt(
                "[1-4] Select slot  |  " +
                "[E] Inspect held item  |  " +
                "[G] Drop  |  [Tab] Close");
        }

        private void UpdateInventoryInput()
        {
            if(Keyboard.current == null || collection == null)
            {
                return; 
            }

            if (ReadSlotKey(out int slot))
            {
                _selectedSlot = slot;
                if (inventoryHUD != null)
                {
                    inventoryHUD.SelectSlot(slot);
                }
            }
            if(Keyboard.current.gKey.wasPressedThisFrame)
            {
                collection.TryDropSlot(_selectedSlot, CalculateDropPosition());
                ShowInventoryPrompt();
                return;
            }
            if(Keyboard.current.eKey.wasPressedThisFrame)
            {
                OmenInteractable item = collection.GetSlot(_selectedSlot);
                if (item != null && playerCamera != null && item.BeginInventoryInspection(playerCamera))
                {
                    OpenInspectionSession(item,true);
                }
            }
        }

        private bool ReadSlotKey(out int index)
        {
            index = -1;
            if (Keyboard.current == null)
            {
                return false;
            }
            if (Keyboard.current.digit1Key.wasPressedThisFrame)
            {
                index = 0;
            }
            else if (Keyboard.current.digit2Key.wasPressedThisFrame)
            {
                index = 1;

            }
            else if (Keyboard.current.digit3Key.wasPressedThisFrame)
            {
                index = 2;
            }
            else if (Keyboard.current.digit4Key.wasPressedThisFrame)
            {
                index = 3;
            }
            return index >= 0;
        }
        private Vector3 CalculateDropPosition()
        {
           Vector3 forward = Vector3.ProjectOnPlane(playerCamera.transform.forward, Vector3.up).normalized;
           if(forward.sqrMagnitude < 0.001f)
           {
               forward = transform.forward;
           }

           Vector3 point = transform.position + forward * dropDistance;
           Vector3 rayOrigin = point + Vector3.up * 2f;
           
           if (Physics.Raycast(
                   rayOrigin,
                   Vector3.down,
                   out RaycastHit hit,
                   5f,
                   dropGroundMask,
                   QueryTriggerInteraction.Ignore))
           {
               return hit.point + Vector3.up * dropHeight;
           }
           return point;
        }
        private void UpdateCardGlow()
        {
            float strongest = 0f;
            foreach (OmenInteractable omen in _nearby)
            {
                if (omen == null || !omen.Caninspect)
                {
                    continue;
                }
                float distance = Vector3.Distance(transform.position, omen.transform.position);
                float strength = 1f - Mathf.InverseLerp(0.8f, 2.5f, distance);
                strongest = Mathf.Max(strongest, strength);
            }
            _glowValue = Mathf.MoveTowards(_glowValue, strongest, Time.deltaTime / 0.4f);
            if(minorCardGlow != null)
            {
                minorCardGlow.alpha = _glowValue;
            }
        }

        private void UpdateFocus()
        {
            _focused = null;
            if (playerCamera != null && Physics.Raycast(playerCamera.transform.position,
                    playerCamera.transform.forward,
                    out RaycastHit hit, rayDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                OmenInteractable omen = hit.collider.GetComponentInParent<OmenInteractable>();
                if (omen != null && _nearby.Contains(omen) && omen.Caninspect)
                {
                    _focused = omen;
                }
            }

            if (_focused == null)
            {
                _holdProgress = 0f;
                SetPrompt("");
            }
            else
            {
                SetPrompt("Hold[E] Inspect Omen");
            }
        }
        private void UpdateInspectHold()
        {
            if (_focused == null || Keyboard.current == null)
            {
                return;
            }

            if (!Keyboard.current.eKey.isPressed)
            {
                _holdProgress = 0f;
                return;
            }

            _holdProgress += Time.deltaTime;
            if (_holdProgress < inspectionHoldSeconds)
            {
                return;
            }

            _holdProgress = 0f;
            BeginInspection(_focused);
        }

        private void BeginInspection(OmenInteractable omen)
        {
            if (playerCamera == null ||
                !omen.BeginInspection(playerCamera))
                return;

            OpenInspectionSession(omen, false);
        }

        private void OpenInspectionSession(OmenInteractable omen, bool fromInventory)
        {
            _inspecting = omen;
            _inspectingHeld = fromInventory;
            _swapPending = false;

            _zoom = 0f;
            _inspectionStartposition = transform.position;

            if (starterInput != null)
            {
                _previousLookEnabled = starterInput.cursorInputForLook;
                starterInput.cursorInputForLook = false;
                starterInput.LookInput(Vector2.zero);
            }

            if (inspectionDescription != null)
            {
                inspectionDescription.text = omen.Description;
            }
            SetPrompt(fromInventory
                ? "[RMB/Esc] Close item  |  Mouse: Rotate  |  Scroll: Zoom"
                : "[E] Collect  |  [RMB/Esc] Leave\n" +
                  "Mouse: Rotate  |  Scroll: Zoom");
            GameEvents.RaiseInspectionViewChanged(true);
            Debug.Log(
                fromInventory
                    ? $"[INVENTORY] Viewing held omen {omen.OmenId}"
                    : $"[INSPECTION] Opened omen {omen.OmenId}");
        }

        private void UpdateInspection()
        {
            if (Keyboard.current == null)
            {
                return;
            }

            if (starterInput != null)
            {
                starterInput.LookInput(Vector2.zero);
            }

            if (Vector3.Distance(transform.position, _inspectionStartposition) > leaveDistance)
            {
                CloseInspection();
                return;
            }
            bool exitPressed = Keyboard.current.escapeKey.wasPressedThisFrame ||
                               (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);
            if (_swapPending)
            {
                if (exitPressed)
                {
                    _swapPending = false;
                    SetPrompt("[E] Collect  |  [RMB/Esc] Leave");
                    return;
                }

                if (ReadSlotKey(out int slot))
                {
                    bool swapped = collection != null &&
                                   collection.TrySwapAndCollect(slot, _inspecting, CalculateDropPosition());
                    if (swapped)
                    {
                        CloseInspection();
                        return;
                    }
                    SetPrompt("Swap failed. Select slot 1-4.");
                }
                return;
            }

            if (exitPressed)
            {
                CloseInspection();
                return;
            }

            if (Mouse.current != null)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                _inspecting.RotateItem(delta);
                
                float scroll = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    _zoom = Mathf.Clamp01(_zoom + Mathf.Sign(scroll) * 0.15f);
                    _inspecting.SetZoom(_zoom);
                }
            }

            if (_inspectingHeld)
            {
                return;
            }

            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                if (collection != null && collection.TryCollect(_inspecting))
                {
                    CloseInspection();
                }
                else if(collection != null && collection.IsFull)
                {
                    _swapPending = true;
                    SetPrompt(
                        "Inventory full!\n" +
                        "[1-4] Choose item to swap  |  " +
                        "[Esc] Cancel");
                }
                else
                {
                    SetPrompt("Unable to collect item.");
                }
            }
        }
        
        private void CloseInspection()
        {
            if (_inspecting == null)
            {
                return;
            }
            _inspecting.EndInspection();
            _inspecting = null;
            
            if (starterInput != null)
            {
                starterInput.cursorInputForLook = _previousLookEnabled;
                starterInput.LookInput(Vector2.zero);
            }

            if (inspectionDescription != null)
            {
                inspectionDescription.text = "";
            }

            if (_inventoryOpen)
            {
                ShowInventoryPrompt();
            }
            else
            {
                SetPrompt("");
            }
            GameEvents.RaiseInspectionViewChanged(false);
            Debug.Log("[INSPECTION] Closed");
        }
        
        private void OnPhaseChanged(RunPhase phase)
        {
            if (phase == RunPhase.Ending ||
                phase == RunPhase.CardSelect)
            {
                CloseInspection();

                _inventoryOpen = false;
                if (inventoryHUD != null)
                {
                    inventoryHUD.SetOpen(false);
                }
                SetPrompt("");
            }
        }

        private void SetPrompt(string message)
        {
            if (interactionPrompt != null)
            {
                interactionPrompt.text = message;
            }
        }
    }
}