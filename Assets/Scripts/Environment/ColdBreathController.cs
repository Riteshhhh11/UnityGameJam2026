
using TMPro;
using UnityEngine;

namespace LuckyNumber
{
    [RequireComponent(typeof(ParticleSystem))]
    public class ColdBreathController : MonoBehaviour
    {
        [Header("Breath Particles")]
        [SerializeField] private ParticleSystem breathFog;

        [SerializeField, Min(1)]
        private int particlesPerBreath = 6;

        [SerializeField, Min(0.1f)]
        private float minimumBreathInterval = 2.5f;

        [SerializeField, Min(0.1f)]
        private float maximumBreathInterval = 3.5f;

        [Header("Temperature Drop Message")]
        [SerializeField] private CanvasGroup coldWarningHUD;
        [SerializeField] private TMP_Text coldWarningText;

        [SerializeField, Min(0.1f)]
        private float messageDuration = 4f;

        [SerializeField] private string coldMessage =
            "THE AIR TURNS BITTERLY COLD";

        [Header("Optional Cold Wind Sound")]
        [SerializeField] private AudioSource coldCueSource;
        [SerializeField] private AudioClip coldCueSound;

        private bool _coldActive;
        private float _nextBreathTime;
        private float _coldStartedAt;

        private void Awake()
        {
            if (breathFog == null)
                breathFog = GetComponent<ParticleSystem>();

            if (breathFog != null)
            {
                // No automatic particle emission.
                var emission = breathFog.emission;
                emission.rateOverTime = 0f;

                breathFog.Stop(
                    true,
                    ParticleSystemStopBehavior
                        .StopEmittingAndClear);
            }

            if (coldWarningHUD != null)
            {
                coldWarningHUD.alpha = 0f;
                coldWarningHUD.interactable = false;
                coldWarningHUD.blocksRaycasts = false;
            }
        }

        private void Update()
        {
            RunState run = GameRunManager.Run;

            bool haunting =
                run != null &&
                (run.Phase == RunPhase.Haunting ||
                 run.Phase == RunPhase.Exorcism);

            if (!haunting)
            {
                if (_coldActive)
                    StopColdEffect();

                return;
            }

            if (!_coldActive)
                StartColdEffect();

            UpdateBreathing();
            UpdateColdMessage();
        }

        private void StartColdEffect()
        {
            _coldActive = true;
            _coldStartedAt = Time.time;

            // First exhalation shortly after awakening.
            _nextBreathTime = Time.time + 0.15f;

            if (breathFog != null)
            {
                breathFog.Clear(true);
                breathFog.Play(true);
            }

            if (coldWarningText != null)
                coldWarningText.text = coldMessage;

            if (coldCueSource != null &&
                coldCueSound != null)
            {
                coldCueSource.PlayOneShot(coldCueSound);
            }

            Debug.Log(
                "[COLD] Temperature dropped. Breath visible.");
        }

        private void UpdateBreathing()
        {
            if (breathFog == null)
                return;

            if (Time.time < _nextBreathTime)
                return;

            // One short visible exhalation.
            breathFog.Emit(particlesPerBreath);

            float interval = Random.Range(
                Mathf.Min(
                    minimumBreathInterval,
                    maximumBreathInterval),
                Mathf.Max(
                    minimumBreathInterval,
                    maximumBreathInterval));

            _nextBreathTime = Time.time + interval;
        }

        private void UpdateColdMessage()
        {
            if (coldWarningHUD == null)
                return;

            float elapsed = Time.time - _coldStartedAt;

            float fadeIn = Mathf.Clamp01(
                elapsed / 0.4f);

            float fadeOut = Mathf.Clamp01(
                (messageDuration - elapsed) / 0.8f);

            coldWarningHUD.alpha =
                Mathf.Min(fadeIn, fadeOut);
        }

        private void StopColdEffect()
        {
            _coldActive = false;

            if (breathFog != null)
            {
                breathFog.Stop(
                    true,
                    ParticleSystemStopBehavior
                        .StopEmittingAndClear);
            }

            if (coldWarningHUD != null)
                coldWarningHUD.alpha = 0f;
        }

        private void OnDisable()
        {
            StopColdEffect();
        }
    }
}
