using System;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LuckyNumber
{
    public class PlayerHidingController : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private TMP_Text hidingPoint;
        
        [SerializeField] private float interactionRange = 3f;
        [SerializeField] private float enterHoldSeconds = 0.8f;

        private CharacterController _character;
        private FirstPersonController _fps;
        private OmenPlayerInteractor _interactor;
        private PlayerNoiseEmitter _noise;
        private StarterAssetsInputs _inputs;
        
        private HidingSpot _currentSpot;
        private float _hold;
        private bool _needsRelease;

        private bool _fpsWasEnabled;
        private bool _interactorWasEnabled;
        private bool _noiseWasEnabled;

        public bool IsHidden => _currentSpot != null;
        public HidingSpot CurrentSpot => _currentSpot;

        private void Awake()
        {
            _character = GetComponent<CharacterController>();
            _fps = GetComponent<FirstPersonController>();
            _interactor = GetComponent<OmenPlayerInteractor>();
            _noise = GetComponent<PlayerNoiseEmitter>();
            _inputs = GetComponent<StarterAssetsInputs>();
        }

        private void Update()
        {
            if (Keyboard.current == null)
            {
                return;
            }
            RunState run = GameRunManager.Run;
            
            bool gameplay = run != null &&
                            (run.Phase == RunPhase.Preparation ||
                             run.Phase == RunPhase.Haunting);
            if (!gameplay)
            {
                if (IsHidden)
                {
                    ExitHiding();
                }
                SetPrompt("");
                return;
            }

            if (IsHidden)
            {
                SetPrompt("[E] Leave hiding spot");
                if (!Keyboard.current.eKey.isPressed)
                {
                    _needsRelease = false;
                }

                if (!_needsRelease && Keyboard.current.eKey.wasPressedThisFrame)
                {
                    ExitHiding();
                }
                return;
            }

            HidingSpot spot = FindLookedAtSpot();
            if (spot == null)
            {
                _hold = 0f;
                SetPrompt("");
                return;
            }
            SetPrompt("Hold [E] Hide");
            if(!Keyboard.current.eKey.isPressed)
            {
                _hold = 0f;
                return;
            }

            _hold += Time.deltaTime;
            
            if (_hold >= enterHoldSeconds)
            {
                _hold = 0f;
                EnterHiding(spot);
            }
        }

        private HidingSpot FindLookedAtSpot()
        {
            if (playerCamera == null)
            {
                return null;
            }

            if (!Physics.Raycast(
                    playerCamera.transform.position,
                    playerCamera.transform.forward,
                    out RaycastHit hit,
                    interactionRange,
                    ~0,
                    QueryTriggerInteraction.Ignore))
            {
                return null;
            }

            return hit.collider.GetComponentInParent<HidingSpot>();
        }

        private void EnterHiding(HidingSpot spot)
        {
            if (spot == null || spot.HiddenPoint == null || spot.ExitPoint == null)
            {
                return;
            }

            _fpsWasEnabled = _fps != null && _fps.enabled;
            _interactorWasEnabled = _interactor != null && _interactor.enabled;
            _noiseWasEnabled = _noise != null && _noise.enabled;

            if (_interactor != null)
            {
                _interactor.enabled = false;
            }

            if (_noise != null)
            {
                _noise.enabled = false;
            }

            if (_fps != null)
            {
                _fps.enabled = false;
            }

            if (_character != null)
            {
                _character.enabled = false;
            }

            Vector3 lookDirection =
                spot.ExitPoint.position -
                spot.HiddenPoint.position;

            lookDirection.y = 0f;

            Quaternion hidingRotation =
                lookDirection.sqrMagnitude > 0.001f
                    ? Quaternion.LookRotation(lookDirection)
                    : spot.HiddenPoint.rotation;

            transform.SetPositionAndRotation(
                spot.HiddenPoint.position,
                hidingRotation);

            if (_inputs != null)
            {
                _inputs.LookInput(Vector2.zero);
            }
            _currentSpot = spot;
            _needsRelease = true;
            Debug.Log($"[HIDING] Entered {spot.name}");

        }

        private void ExitHiding()
        {
            HidingSpot spot = _currentSpot;
            if (spot == null)
            {
                return;
            }
            transform.SetPositionAndRotation(spot.ExitPoint.position, spot.ExitPoint.rotation);
            _currentSpot = null;
            bool runEnded = GameRunManager.Run != null &&
                            GameRunManager.Run.Phase == RunPhase.Ending;
            if(_character != null)
            {
                _character.enabled = true;
            }
            if (!runEnded)
            {
                if (_fps != null) _fps.enabled = _fpsWasEnabled;
                if (_interactor != null) _interactor.enabled = _interactorWasEnabled;
                if (_noise != null) _noise.enabled = _noiseWasEnabled;
            }

            if (_inputs != null)
            {
                _inputs.enabled = true;
            }
            _needsRelease = true;
            Debug.Log($"[HIDING] Exited {spot.name}");
            
            if(_fps != null)
            {
                _fps.enabled = _fpsWasEnabled;
            }
            if(_interactor != null)
            {
                _interactor.enabled = _interactorWasEnabled;
            }
            if(_noise != null)
            {
                _noise.enabled = _noiseWasEnabled;
            }
            if(_inputs != null)
            {
                _inputs.enabled = true;
            }
            _needsRelease = true;
            Debug.Log($"[HIDING] Exited {spot.name}");
        }
        
        private void SetPrompt(string text)
        {
            if (hidingPoint != null)
            {
                hidingPoint.text = text;
            }
        }
    }
}