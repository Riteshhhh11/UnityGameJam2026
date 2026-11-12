
using UnityEngine;
using UnityEngine.InputSystem;

namespace LuckyNumber
{
    [RequireComponent(typeof(Light))]
    public class PlayerFlashlight : MonoBehaviour
    {
        [Header("Flashlight")]
        [SerializeField] private bool startOn = true;

        [SerializeField, Min(0.02f)]
        private float fadeDuration = 0.12f;

        [Header("Subtle Light Flicker")]
        [SerializeField, Range(0f, 0.15f)]
        private float flickerAmount = 0.035f;

        [SerializeField, Min(0f)]
        private float flickerSpeed = 6f;

        [Header("Optional Sound")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip toggleSound;

        private Light _spotLight;
        private float _normalIntensity;
        private bool _switchedOn;
        
        public bool IsOn =>
            _switchedOn && IsGameplayPhase();

        private void Awake()
        {
            _spotLight = GetComponent<Light>();

            _normalIntensity = _spotLight.intensity;
            _switchedOn = startOn;
            
            _spotLight.intensity = 0f;
            _spotLight.enabled = false;
        }

        private void Update()
        {
            bool gameplay = IsGameplayPhase();

            if (gameplay &&
                Keyboard.current != null &&
                Keyboard.current.fKey.wasPressedThisFrame)
            {
                ToggleFlashlight();
            }

            if (!gameplay)
            {
                _spotLight.intensity = 0f;
                _spotLight.enabled = false;
                return;
            }

            float targetIntensity = 0f;

            if (_switchedOn)
            {
                //natural fluctuation
                float noise = Mathf.PerlinNoise(
                    Time.time * flickerSpeed,
                    0.37f);

                float multiplier =
                    1f - flickerAmount * noise;

                targetIntensity =
                    _normalIntensity * multiplier;
            }

            float changePerSecond =
                _normalIntensity /
                Mathf.Max(0.02f, fadeDuration);

            _spotLight.intensity =
                Mathf.MoveTowards(
                    _spotLight.intensity,
                    targetIntensity,
                    changePerSecond * Time.deltaTime);

            _spotLight.enabled =
                _spotLight.intensity > 0.001f;
        }

        private void ToggleFlashlight()
        {
            _switchedOn = !_switchedOn;

            if (audioSource != null &&
                toggleSound != null)
            {
                audioSource.PlayOneShot(toggleSound);
            }

            Debug.Log(
                "[FLASHLIGHT] " +
                (_switchedOn ? "ON" : "OFF"));
        }

        private static bool IsGameplayPhase()
        {
            RunState run = GameRunManager.Run;

            return run != null &&
                (run.Phase == RunPhase.Preparation ||
                 run.Phase == RunPhase.Haunting ||
                 run.Phase == RunPhase.Exorcism);
        }
    }
}
