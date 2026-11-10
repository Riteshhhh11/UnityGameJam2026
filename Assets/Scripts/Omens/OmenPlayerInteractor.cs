using System;
using System.Collections.Generic;
using StarterAssets;
using TMPro;
using Unity.Mathematics;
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
            UpdateCardGlow();

            if (_inspecting != null)
            {
                UpdateInspection();
                return;
            }
            UpdateFocus();
            UpdateInspectHold();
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

            if (Keyboard.current.eKey.isPressed)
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
            if (playerCamera == null || !omen.BeginInspection(playerCamera))
            {
                return;
            }

            _inspecting = omen;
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
            SetPrompt(
                "[E] Collect  |  [RMB/Esc] Leave\n" +
                "Mouse: Rotate  |  Scroll: Zoom");
            
            GameEvents.RaiseInspectionViewChanged(true);
            Debug.Log(
                $"[INSPECTION] Opened omen {omen.OmenId}");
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
            if(Keyboard.current.escapeKey.wasPressedThisFrame || (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame))
            {
                CloseInspection();
                return;
            }

            if (Mouse.current != null)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                _inspecting.RotateItem(delta);
                
                float scroll = Mouse.current.scroll.ReadValue().y;
                if(Mathf.Abs(scroll) > 0.01f)
                {
                    _zoom = Mathf.Clamp01(_zoom + Mathf.Sign(scroll) * 0.15f);
                    _inspecting.SetZoom(_zoom);
                }
            }
            if(Keyboard.current.eKey.wasPressedThisFrame)
            {
                if (collection != null && collection.TryCollect(_inspecting))
                {
                    CloseInspection();
                }
                else
                {
                    SetPrompt(
                        "Collection failed / inventory full\n" +
                        "[RMB/Esc] Leave"); 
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

            SetPrompt("");
            GameEvents.RaiseInspectionViewChanged(false);
            Debug.Log("[INSPECTION] Closed");
        }
        
        private void OnPhaseChanged(RunPhase phase)
        {
            if (phase != RunPhase.Ending && phase != RunPhase.CardSelect)
            {
                CloseInspection();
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