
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
        
        private float _devilUnlimitedUntil;
        private float _devilNoRegenUntil;
        private float _devilSprintMultiplier = 1f;

        public void ActivateDevilUpright(
            float seconds,
            float speedMultiplier)
        {
            _devilUnlimitedUntil =
                Time.time + Mathf.Max(0f, seconds);

            _devilSprintMultiplier =
                Mathf.Max(1f, speedMultiplier);

            Debug.Log(
                "[STAMINA] Devil Upright activated.");
        }

        public void ActivateDevilReversed(float seconds)
        {
            _devilNoRegenUntil =
                Time.time + Mathf.Max(0f, seconds);

            Debug.Log(
                "[STAMINA] Devil Reversed activated.");
        }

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

            bool devilUnlimited =
                Time.time < _devilUnlimitedUntil;

            bool devilRegenBlocked =
                Time.time < _devilNoRegenUntil;

            bool moving = _input.move.sqrMagnitude > 0.01f;

            bool wantsSprint =
                gameplay &&
                _fps.enabled &&
                moving &&
                _input.sprint;

            if (_exhausted &&
                _current >= Mathf.Min(
                    recoverToSprintAt,
                    maxStaminaSeconds))
            {
                _exhausted = false;
            }

            IsSprinting =
                wantsSprint &&
                (devilUnlimited ||
                 (!_exhausted && _current > 0f));

            // Unlimited sprint skips stamina consumption.
            if (IsSprinting && !devilUnlimited)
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
            // Reversed blocks regeneration while active.
            else if (!IsSprinting && !devilRegenBlocked)
            {
                _current = Mathf.Min(
                    maxStaminaSeconds,
                    _current +
                    Time.deltaTime * regenPerSecond);
            }

            // Keep Starter Assets movement unchanged
            // outside The Devil's temporary effect.
            _fps.SprintSpeed = IsSprinting
                ? _originalSprintSpeed *
                  (devilUnlimited ? _devilSprintMultiplier : 1f)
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
            
            _devilUnlimitedUntil = 0f;
            _devilNoRegenUntil = 0f;
            _devilSprintMultiplier = 1f;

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
