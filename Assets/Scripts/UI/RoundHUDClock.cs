
using TMPro;
using UnityEngine;

namespace LuckyNumber
{
    public class RoundHUDClock : MonoBehaviour
    {
        [Header("Clock UI")]
        [SerializeField] private CanvasGroup clockCanvas;
        [SerializeField] private RectTransform minuteHand;
        [SerializeField] private RectTransform secondHand;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text phaseText;

        [Header("Dial Settings")]
        [SerializeField] private float minutesPerRotation = 12f;

        [Header("Ticking Sound")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip tickSound;

        [SerializeField, Range(0f, 1f)]
        private float normalTickVolume = 0.12f;

        [SerializeField, Range(0f, 1f)]
        private float warningTickVolume = 0.55f;

        [SerializeField, Range(0f, 1f)]
        private float hauntingTickVolume = 0.25f;

        private int _lastTickSecond = -1;

        private void Awake()
        {
            if (clockCanvas == null)
                clockCanvas = GetComponent<CanvasGroup>();

            SetVisible(false);
        }

        private void Update()
        {
            RunState run = GameRunManager.Run;

            if (run == null)
            {
                SetVisible(false);
                return;
            }

            bool isPlaying =
                run.Phase == RunPhase.Preparation ||
                run.Phase == RunPhase.Haunting ||
                run.Phase == RunPhase.Exorcism;

            SetVisible(isPlaying);

            if (!isPlaying)
            {
                _lastTickSecond = -1;
                return;
            }

            float elapsed = Mathf.Max(0f, run.ElapsedSeconds);

            UpdateHands(elapsed);
            UpdateText(run, elapsed);
            UpdateTick(elapsed);
        }

        private void UpdateHands(float seconds)
        {
            // Game-specific 12-minute dial.
            float minuteAngle =
                -360f * seconds /
                (Mathf.Max(1f, minutesPerRotation) * 60f);

            // Second hand completes a rotation every 60 sec.
            float secondAngle = -6f * seconds;

            if (minuteHand != null)
            {
                minuteHand.localRotation =
                    Quaternion.Euler(0f, 0f, minuteAngle);
            }

            if (secondHand != null)
            {
                secondHand.localRotation =
                    Quaternion.Euler(0f, 0f, secondAngle);
            }
        }

        private void UpdateText(RunState run, float seconds)
        {
            int totalSeconds = Mathf.FloorToInt(seconds);

            if (timeText != null)
            {
                timeText.text =
                    $"{totalSeconds / 60:00}:" +
                    $"{totalSeconds % 60:00}";
            }

            if (phaseText == null)
                return;

            if (run.Phase == RunPhase.Preparation)
            {
                if (seconds >= 270f)
                {
                    phaseText.text = "AWAKENING";
                    phaseText.color =
                        new Color(1f, 0.65f, 0.3f);
                }
                else
                {
                    phaseText.text = "QUIET";
                    phaseText.color = Color.white;
                }
            }
            else if (run.Phase == RunPhase.Haunting)
            {
                phaseText.text = "HAUNTED";
                phaseText.color =
                    new Color(0.9f, 0.3f, 0.3f);
            }
            else if (run.Phase == RunPhase.Exorcism)
            {
                phaseText.text = "RITUAL";
                phaseText.color =
                    new Color(1f, 0.8f, 0.35f);
            }
        }

        private void UpdateTick(float seconds)
        {
            int wholeSecond = Mathf.FloorToInt(seconds);

            if (_lastTickSecond < 0)
            {
                _lastTickSecond = wholeSecond;
                return;
            }

            if (wholeSecond == _lastTickSecond)
                return;

            _lastTickSecond = wholeSecond;

            if (audioSource == null || tickSound == null)
                return;

            float volume;

            if (seconds < 270f)
            {
                volume = normalTickVolume;
            }
            else if (seconds < 300f)
            {
                volume = warningTickVolume;
            }
            else
            {
                volume = hauntingTickVolume;
            }

            audioSource.PlayOneShot(tickSound, volume);
        }

        private void SetVisible(bool visible)
        {
            if (clockCanvas == null)
                return;

            clockCanvas.alpha = visible ? 1f : 0f;
            clockCanvas.blocksRaycasts = false;
            clockCanvas.interactable = false;
        }
    }
}
