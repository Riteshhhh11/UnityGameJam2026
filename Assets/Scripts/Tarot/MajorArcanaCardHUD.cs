
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    public class MajorArcanaCardHUD : MonoBehaviour
    {
        [Header("Main HUD")]
        [SerializeField] private CanvasGroup hudCanvas;
        [SerializeField] private CanvasGroup tarotHolderBacking;

        [Header("Q Hold Progress")]
        [SerializeField] private MajorArcanaManager majorManager;
        [SerializeField] private Image qHoldFill;
        [SerializeField] private CanvasGroup qHoldGroup;

        [Header("Card Visuals")]
        [SerializeField] private RectTransform cardFace;
        [SerializeField] private Image cardFrame;
        [SerializeField] private Image cardArtwork;
        [SerializeField] private Sprite wheelOfFortuneSprite;
        [SerializeField] private Image shadeOverlay;
        [SerializeField] private CanvasGroup readyGlow;

        [Header("Texts")]
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private TMP_Text outcomeText;

        [Header("Polish")]
        [SerializeField, Min(0.1f)]
        private float flipDuration = 0.55f;

        [SerializeField, Min(0.1f)]
        private float glowPulseSpeed = 2.5f;

        [SerializeField, Range(0f, 1f)]
        private float maxGlowAlpha = 0.4f;

        [SerializeField, Range(0f, 1f)]
        private float dormantDarkness = 0.6f;

        [SerializeField, Range(0f, 1f)]
        private float spentDarkness = 0.35f;

        [Header("Frame Colours")]
        [SerializeField] private Color dormantFrameColor =
            new Color(0.32f, 0.32f, 0.35f);

        [SerializeField] private Color readyFrameColor =
            new Color(0.88f, 0.68f, 0.3f);

        [SerializeField] private Color spentFrameColor =
            new Color(0.48f, 0.42f, 0.45f);

        [Header("Optional Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip readySound;
        [SerializeField] private AudioClip flipSound;
        [SerializeField] private AudioClip uprightSound;
        [SerializeField] private AudioClip reversedSound;

        private Vector3 _originalScale;
        private Quaternion _originalRotation;

        private bool _wasReady;
        private bool _isFlipping;

        private FateOutcome _shownOutcome =
            FateOutcome.Unrolled;

        private Coroutine _flipCoroutine;

        private void Awake()
        {
            if (hudCanvas == null)
                hudCanvas = GetComponent<CanvasGroup>();

            if (cardFace != null)
            {
                _originalScale = cardFace.localScale;
                _originalRotation = cardFace.localRotation;
            }

            if (cardArtwork != null &&
                wheelOfFortuneSprite != null)
            {
                cardArtwork.sprite = wheelOfFortuneSprite;
            }

            SetVisible(false);
            ResetCardVisuals();
        }

        private void OnEnable()
        {
            GameEvents.RunGenerated += OnRunGenerated;
        }

        private void OnDisable()
        {
            GameEvents.RunGenerated -= OnRunGenerated;
            StopFlip();
        }

        private void OnRunGenerated(RunState run)
        {
            StopFlip();

            _wasReady = false;
            _shownOutcome = FateOutcome.Unrolled;

            ResetCardVisuals();
        }

        private void Update()
        {
            RunState run = GameRunManager.Run;

            if (run == null)
            {
                SetVisible(false);
                return;
            }

            bool gameplay =
                run.Phase == RunPhase.Preparation ||
                run.Phase == RunPhase.Haunting ||
                run.Phase == RunPhase.Exorcism;

            SetVisible(gameplay);
            UpdateQHoldProgress(run, gameplay);

            if (!gameplay)
            {
                StopFlip();
                return;
            }

            FateOutcome outcome = run.majorOutcome;

            // The existing MajorArcanaManager has
            // completed the fate roll.
            if (outcome != FateOutcome.Unrolled)
            {
                if (_shownOutcome != outcome)
                {
                    _shownOutcome = outcome;

                    StopFlip();

                    _flipCoroutine =
                        StartCoroutine(
                            AnimateFateReveal(outcome));
                }
                else if (!_isFlipping)
                {
                    ShowSpent(outcome);
                }

                return;
            }

            if (_isFlipping)
                return;

            // First accepted offering unlocks
            // Wheel of Fortune.
            bool ready = run.ritualProgress >= 1;

            if (ready && !_wasReady)
            {
                PlaySound(readySound);
            }

            _wasReady = ready;

            if (ready)
                ShowReady();
            else
                ShowDormant();
        }

        private void UpdateQHoldProgress(RunState run, bool gameplay)
        {
            // Display only when ready and not yet used.
            bool ready = gameplay &&
                         run.ritualProgress >= 1 &&
                         run.majorOutcome == FateOutcome.Unrolled;

            if (qHoldGroup != null)
            {
                qHoldGroup.alpha = ready ? 1f : 0f;
                qHoldGroup.interactable = false;
                qHoldGroup.blocksRaycasts = false;
            }

            if (qHoldFill != null)
            {
                qHoldFill.fillAmount = ready && majorManager != null
                    ? Mathf.Clamp01(majorManager.QHoldProgress01)
                    : 0f;
            }
        }

        private void ShowDormant()
        {
            SetFrameColor(dormantFrameColor);
            SetDarkness(dormantDarkness);

            if (readyGlow != null)
                readyGlow.alpha = 0f;

            if (stateText != null)
            {
                stateText.text = "DORMANT";
                stateText.color = Color.gray;
            }

            if (hintText != null)
                hintText.text = "FIRST OFFERING AWAKENS IT";

            if (outcomeText != null)
                outcomeText.text = "";
        }

        private void ShowReady()
        {
            float pulse =
                (Mathf.Sin(
                    Time.unscaledTime *
                    glowPulseSpeed) + 1f) * 0.5f;

            SetFrameColor(
                Color.Lerp(
                    readyFrameColor * 0.75f,
                    readyFrameColor,
                    pulse));

            SetDarkness(0.05f);

            if (readyGlow != null)
            {
                readyGlow.alpha =
                    maxGlowAlpha *
                    Mathf.Lerp(0.45f, 1f, pulse);
            }

            if (stateText != null)
            {
                stateText.text = "READY";
                stateText.color = readyFrameColor;
            }

            if (hintText != null)
                hintText.text = "HOLD Q  •  1.5s";

            if (outcomeText != null)
                outcomeText.text = "";
        }

        private IEnumerator AnimateFateReveal(
            FateOutcome outcome)
        {
            _isFlipping = true;

            if (stateText != null)
            {
                stateText.text = "FATE IS TURNING";
                stateText.color = readyFrameColor;
            }

            if (hintText != null)
                hintText.text = "";

            if (outcomeText != null)
                outcomeText.text = "";

            if (readyGlow != null)
                readyGlow.alpha = 0f;

            SetDarkness(0f);
            PlaySound(flipSound);

            if (cardFace == null)
            {
                ShowSpent(outcome);
                _isFlipping = false;
                _flipCoroutine = null;
                yield break;
            }

            float halfDuration =
                Mathf.Max(0.05f, flipDuration * 0.5f);

            float elapsed = 0f;

            // First half: shrink the card horizontally.
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(
                    elapsed / halfDuration);

                SetFaceScaleX(
                    Mathf.Lerp(
                        _originalScale.x,
                        0.01f,
                        t));

                yield return null;
            }

            // Reversed fate turns the card upside down.
            float angle =
                outcome == FateOutcome.Reversed
                    ? 180f
                    : 0f;

            cardFace.localRotation =
                _originalRotation *
                Quaternion.Euler(0f, 0f, angle);

            // Second half: reveal the chosen orientation.
            elapsed = 0f;

            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(
                    elapsed / halfDuration);

                SetFaceScaleX(
                    Mathf.Lerp(
                        0.01f,
                        _originalScale.x,
                        t));

                yield return null;
            }

            cardFace.localScale = _originalScale;

            ShowSpent(outcome);

            PlaySound(
                outcome == FateOutcome.Upright
                    ? uprightSound
                    : reversedSound);

            _isFlipping = false;
            _flipCoroutine = null;
        }

        private void ShowSpent(FateOutcome outcome)
        {
            SetFrameColor(spentFrameColor);
            SetDarkness(spentDarkness);

            if (readyGlow != null)
                readyGlow.alpha = 0f;

            if (cardFace != null)
            {
                cardFace.localRotation =
                    _originalRotation *
                    Quaternion.Euler(
                        0f,
                        0f,
                        outcome == FateOutcome.Reversed
                            ? 180f
                            : 0f);
            }

            if (stateText != null)
            {
                stateText.text = "SPENT";
                stateText.color = Color.gray;
            }

            if (hintText != null)
                hintText.text = "FATE HAS BEEN CAST";

            if (outcomeText != null)
            {
                if (outcome == FateOutcome.Upright)
                {
                    outcomeText.text = "UPRIGHT";
                    outcomeText.color =
                        new Color(0.6f, 0.9f, 0.7f);
                }
                else
                {
                    outcomeText.text = "REVERSED";
                    outcomeText.color =
                        new Color(0.95f, 0.4f, 0.4f);
                }
            }
        }

        private void ResetCardVisuals()
        {
            if (cardFace != null)
            {
                cardFace.localScale = _originalScale;
                cardFace.localRotation = _originalRotation;
            }

            ShowDormant();
        }

        private void StopFlip()
        {
            if (_flipCoroutine != null)
            {
                StopCoroutine(_flipCoroutine);
                _flipCoroutine = null;
            }

            _isFlipping = false;
        }

        private void SetFaceScaleX(float x)
        {
            if (cardFace == null)
                return;

            Vector3 scale = _originalScale;
            scale.x = x;
            cardFace.localScale = scale;
        }

        private void SetFrameColor(Color color)
        {
            if (cardFrame != null)
                cardFrame.color = color;
        }

        private void SetDarkness(float alpha)
        {
            if (shadeOverlay == null)
                return;

            Color color = Color.black;
            color.a = alpha;

            shadeOverlay.color = color;
        }

        private void SetVisible(bool visible)
        {
            if (hudCanvas == null)
                return;

            hudCanvas.alpha = visible ? 1f : 0f;
            hudCanvas.interactable = false;
            hudCanvas.blocksRaycasts = false;

            if (tarotHolderBacking != null)
            {
                tarotHolderBacking.alpha = visible ? 1f : 0f;
                tarotHolderBacking.interactable = false;
                tarotHolderBacking.blocksRaycasts = false;
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip);
        }
    }
}
