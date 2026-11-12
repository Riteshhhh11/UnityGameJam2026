
using StarterAssets;
using UnityEngine;

namespace LuckyNumber
{
    // Keeps Starter Assets' existing movement intact.
    // No runtime objects created.
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(FirstPersonController))]
    [RequireComponent(typeof(StarterAssetsInputs))]
    public sealed class PlayerStamina : MonoBehaviour
    {
        [Header("Stamina")]
        [SerializeField, Min(0.1f)]
        private float maxStaminaSeconds = 6f;

        [SerializeField, Min(0.01f)]
        private float regenPerSecond = 0.85f;

        [SerializeField, Min(0.1f)]
        private float recoverToSprintAt = 1f;

        private FirstPersonController _fps;
        private StarterAssetsInputs _input;

        private float _originalSprintSpeed;
        private float _current;
        private bool _exhausted;

        public float Current => _current;
        public float Maximum => maxStaminaSeconds;

        public float Normalized =>
            maxStaminaSeconds > 0f
                ? _current / maxStaminaSeconds
                : 0f;

        public bool IsSprinting { get; private set; }

        // Controlled by MinorArcanaEffects.
        public bool SilentSprint { get; set; }
        public float ExtraHearingRadius { get; set; }
        public float DrainMultiplier { get; set; } = 1f;

        private void Awake()
        {
            _fps = GetComponent<FirstPersonController>();
            _input = GetComponent<StarterAssetsInputs>();

            _originalSprintSpeed = _fps.SprintSpeed;
            _current = maxStaminaSeconds;
        }

        private void Update()
        {
            if (_fps == null || _input == null)
                return;

            RunState run = GameRunManager.Run;

            bool gameplay = run != null &&
                (run.Phase == RunPhase.Preparation ||
                 run.Phase == RunPhase.Haunting ||
                 run.Phase == RunPhase.Exorcism);

            bool moving = _input.move.sqrMagnitude > 0.01f;

            bool wantsSprint =
                gameplay &&
                _fps.enabled &&
                moving &&
                _input.sprint;

            if (_exhausted &&
                _current >= Mathf.Min(
                    recoverToSprintAt, maxStaminaSeconds))
            {
                _exhausted = false;
            }

            IsSprinting =
                wantsSprint &&
                !_exhausted &&
                _current > 0f;

            if (IsSprinting)
            {
                _current = Mathf.Max(
                    0f,
                    _current -
                    Time.deltaTime *
                    Mathf.Max(0f, DrainMultiplier));

                if (_current <= 0f)
                {
                    _exhausted = true;
                    IsSprinting = false;
                }
            }
            else
            {
                _current = Mathf.Min(
                    maxStaminaSeconds,
                    _current + Time.deltaTime * regenPerSecond);
            }

            // Starter Assets reads SprintSpeed
            // in its own Update.
            _fps.SprintSpeed = IsSprinting
                ? _originalSprintSpeed
                : _fps.MoveSpeed;
        }

        public void Refill()
        {
            _current = maxStaminaSeconds;
            _exhausted = false;

            Debug.Log("[STAMINA] Refilled");
        }

        public void ResetForRun()
        {
            Refill();

            SilentSprint = false;
            ExtraHearingRadius = 0f;
            DrainMultiplier = 1f;
        }

        private void OnDisable()
        {
            if (_fps != null)
                _fps.SprintSpeed = _originalSprintSpeed;

            IsSprinting = false;
        }
    }
}
