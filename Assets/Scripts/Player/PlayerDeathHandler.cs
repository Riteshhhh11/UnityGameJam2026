using StarterAssets;
using UnityEngine;

namespace LuckyNumber
{
    public class PlayerDeathHandler : MonoBehaviour
    {
        private FirstPersonController _fps;
        private OmenPlayerInteractor _interactor;
        private PlayerNoiseEmitter _noise;
        private StarterAssetsInputs _inputs;

        private void Awake()
        {
            _fps = GetComponent<FirstPersonController>();
            _interactor = GetComponent<OmenPlayerInteractor>();
            _noise = GetComponent<PlayerNoiseEmitter>();
            _inputs = GetComponent<StarterAssetsInputs>();
        }

        private void OnEnable()  => GameEvents.PhaseChanged += OnPhaseChanged;
        private void OnDisable() => GameEvents.PhaseChanged -= OnPhaseChanged;

        private void OnPhaseChanged(RunPhase phase)
        {
            if (phase == RunPhase.Ending)
                SetControl(false);
            else if (phase == RunPhase.Preparation)
                SetControl(true);   // new run starts: give control back
        }

        private void SetControl(bool enabledState)
        {
            if (!enabledState && _inputs != null)
            {
                // Clear held input so nothing is "stuck" if control returns later.
                _inputs.MoveInput(Vector2.zero);
                _inputs.LookInput(Vector2.zero);
                _inputs.JumpInput(false);
                _inputs.SprintInput(false);
            }

            if (_fps != null) _fps.enabled = enabledState;
            if (_interactor != null) _interactor.enabled = enabledState;
            if (_noise != null) _noise.enabled = enabledState;

            Cursor.lockState = enabledState ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabledState;
        }
    }
}