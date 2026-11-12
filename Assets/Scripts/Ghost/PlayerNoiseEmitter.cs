
using StarterAssets;
using UnityEngine;

namespace LuckyNumber
{
    public class PlayerNoiseEmitter : MonoBehaviour
    {
        [SerializeField]
        private GhostThreatManager threat;

        [SerializeField]
        private float noiseInterval = 0.35f;

        [SerializeField]
        private float minimumMoveSpeed = 0.5f;

        private StarterAssetsInputs _inputs;
        private PlayerHidingController _hiding;
        private PlayerStamina _stamina;

        private Vector3 _lastPosition;

        private float _nextNoiseTime;
        private float _nextBreathingTime;

        private void Awake()
        {
            _inputs = GetComponent<StarterAssetsInputs>();
            _hiding = GetComponent<PlayerHidingController>();
            _stamina = GetComponent<PlayerStamina>();
        }

        private void OnEnable()
        {
            _lastPosition = transform.position;
            _nextNoiseTime = Time.time;
            _nextBreathingTime = Time.time;
        }

        private void Update()
        {
            Vector3 movement =
                transform.position - _lastPosition;

            _lastPosition = transform.position;

            RunState run = GameRunManager.Run;

            if (run == null ||
                run.Phase != RunPhase.Haunting ||
                threat == null ||
                (_hiding != null && _hiding.IsHidden))
            {
                return;
            }

            // Resolve drawback:
            // Audible breathing even while stationary.
            if (_stamina != null &&
                _stamina.ExtraHearingRadius > 0f &&
                Time.time >= _nextBreathingTime)
            {
                GameEvents.RaiseNoiseEmitted(
                    transform.position,
                    _stamina.ExtraHearingRadius);

                _nextBreathingTime = Time.time + 1.25f;
            }

            movement.y = 0f;

            float speed =
                movement.magnitude /
                Mathf.Max(Time.deltaTime, 0.0001f);

            if (speed < minimumMoveSpeed ||
                Time.time < _nextNoiseTime)
            {
                return;
            }

            bool sprinting = _stamina != null
                ? _stamina.IsSprinting
                : (_inputs != null && _inputs.sprint);

            // Stillness blessing:
            // Sprinting produces no footstep noise.
            if (sprinting &&
                _stamina != null &&
                _stamina.SilentSprint)
            {
                return;
            }

            float radius = sprinting
                ? threat.SprintHearingRange
                : threat.WalkHearingRange;

            if (_stamina != null)
            {
                radius += _stamina.ExtraHearingRadius;
            }

            GameEvents.RaiseNoiseEmitted(
                transform.position,
                radius);

            _nextNoiseTime =
                Time.time + noiseInterval;
        }
    }
}
