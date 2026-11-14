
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
        [SerializeField] private Sprite devilSprite;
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

        [Header("Burn Away - Major Card Only")]
        [SerializeField] private Image burnOverlay;
        [SerializeField, Min(0f)] private float outcomePreviewSeconds = 0.75f;
        [SerializeField, Min(0.1f)] private float burnDuration = 1.1f;
        [SerializeField] private Vector2 burnRiseOffset = new Vector2(0f, 22f);
        [SerializeField, Range(0.2f, 1f)] private float burnEndScale = 0.68f;
        [SerializeField] private AudioClip burnSound;

        private Vector3 _originalScale;
        private Quaternion _originalRotation;
        private Vector2 _originalAnchoredPosition;
        private Color _originalArtworkColor = Color.white;

        private bool _wasReady;
        private bool _isFlipping;
        private bool _isBurning;
        private bool _majorConsumed;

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
                _originalAnchoredPosition = cardFace.anchoredPosition;
            }

            if (cardArtwork != null)
            {
                _originalArtworkColor = cardArtwork.color;
                if (wheelOfFortuneSprite != null)
                    cardArtwork.sprite = wheelOfFortuneSprite;
            }

            ResetCardVisuals();
            SetVisible(false);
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

            // A fresh run gets a fresh Major card.
            _majorConsumed = false;
            _isBurning = false;
            _wasReady = false;
            _shownOutcome = FateOutcome.Unrolled;

            ResetCardVisuals();
            UpdateSelectedMajorArtwork(run);
        }

        private void Update()
        {
            RunState run = GameRunManager.Run;

            if (run == null)
            {
                SetVisible(false);
                return;
            }
            
            if (!_majorConsumed && !_isBurning && !_isFlipping)
            {
                UpdateSelectedMajorArtwork(run);
            }


            bool gameplay =
                run.Phase == RunPhase.Preparation ||
                run.Phase == RunPhase.Haunting ||
                run.Phase == RunPhase.Exorcism;

            // If the run ended, hide normally and stop in-flight visuals.
            if (!gameplay)
            {
                SetVisible(false);
                UpdateQHoldProgress(run, false);
                StopFlip();
                return;
            }

            // CRITICAL: the Major card must stay gone after burning.
            if (_majorConsumed)
            {
                SetVisible(false);
                UpdateQHoldProgress(run, false);
                return;
            }

            // SetVisible deliberately DOES NOT overwrite alpha while burning.
            SetVisible(true);
            UpdateQHoldProgress(run, true);

            FateOutcome outcome = run.majorOutcome;

            // The manager writes this value after the Q-hold succeeds.
            if (outcome != FateOutcome.Unrolled)
            {
                if (_shownOutcome != outcome)
                {
                    _shownOutcome = outcome;
                    StopFlip();

                    Debug.Log($"[MAJOR HUD] Fate detected: {outcome}. Starting flip and burn.");
                    _flipCoroutine = StartCoroutine(AnimateFateReveal(outcome));
                }
                // Do NOT call ShowSpent() repeatedly here. The coroutine
                // owns the flip, preview, burn and permanent disappearance.
                return;
            }

            if (_isFlipping)
                return;

            bool ready = run.ritualProgress >= 1;

            if (ready && !_wasReady)
                PlaySound(readySound);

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
                // Still consume the HUD even if a visual reference was omitted.
                Debug.LogWarning("[MAJOR HUD] CardFace missing; skipping flip visual.");
                ConsumeMajorCard();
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

            // Briefly let the player see the revealed orientation.
            if (outcomePreviewSeconds > 0f)
                yield return new WaitForSecondsRealtime(outcomePreviewSeconds);

            // This now executes for either Upright or Reversed.
            yield return BurnAway();

            ConsumeMajorCard();
            _isFlipping = false;
            _flipCoroutine = null;
        }

        private IEnumerator BurnAway()
        {
            _isBurning = true;
            PlaySound(burnSound);

            if (readyGlow != null)
                readyGlow.alpha = 0f;

            if (qHoldGroup != null)
                qHoldGroup.alpha = 0f;

            Vector2 startPosition = cardFace.anchoredPosition;
            Vector3 startScale = cardFace.localScale;
            Color startArtwork = cardArtwork != null ? cardArtwork.color : Color.white;
            Color startFrame = cardFrame != null ? cardFrame.color : Color.white;
            Color startShade = shadeOverlay != null ? shadeOverlay.color : Color.black;

            float elapsed = 0f;
            float duration = Mathf.Max(0.1f, burnDuration);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t * (3f - 2f * t);

                // Bright orange flash followed by charring and fading.
                if (burnOverlay != null)
                {
                    float firePulse = 0.85f + 0.15f * Mathf.Sin(elapsed * 35f);
                    float burnPeak = Mathf.Sin(t * Mathf.PI);
                    burnOverlay.color = new Color(
                        1f,
                        Mathf.Lerp(0.45f, 0.12f, t),
                        0.015f,
                        Mathf.Clamp01(burnPeak * firePulse * 0.92f));
                }

                if (cardArtwork != null)
                {
                    cardArtwork.color = Color.Lerp(
                        startArtwork,
                        new Color(0.08f, 0.035f, 0.02f, 0f),
                        eased);
                }

                if (cardFrame != null)
                {
                    cardFrame.color = Color.Lerp(
                        startFrame,
                        new Color(0.1f, 0.04f, 0.02f, 0f),
                        eased);
                }

                if (shadeOverlay != null)
                {
                    shadeOverlay.color = Color.Lerp(
                        startShade,
                        new Color(0.08f, 0.025f, 0.01f, 0f),
                        eased);
                }

                cardFace.localScale = Vector3.Lerp(
                    startScale,
                    _originalScale * burnEndScale,
                    eased);
                cardFace.anchoredPosition = Vector2.Lerp(
                    startPosition,
                    startPosition + burnRiseOffset,
                    eased);

                // Fade the entire Major card. Update() will not reset
                // this alpha to 1 while _isBurning is true.
                if (hudCanvas != null)
                    hudCanvas.alpha = 1f - eased;

                yield return null;
            }

            _isBurning = false;
        }

        private void ConsumeMajorCard()
        {
            _majorConsumed = true;
            _isBurning = false;

            if (readyGlow != null)
                readyGlow.alpha = 0f;
            if (qHoldGroup != null)
                qHoldGroup.alpha = 0f;
            if (qHoldFill != null)
                qHoldFill.fillAmount = 0f;

            if (cardFace != null)
                cardFace.gameObject.SetActive(false);

            SetVisible(false);
            Debug.Log("[MAJOR HUD] Card burned and permanently hidden until the next run.");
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
            _isBurning = false;

            if (cardFace != null)
            {
                cardFace.gameObject.SetActive(true);
                cardFace.localScale = _originalScale;
                cardFace.localRotation = _originalRotation;
                cardFace.anchoredPosition = _originalAnchoredPosition;
            }

            if (cardArtwork != null)
                cardArtwork.color = _originalArtworkColor;

            if (burnOverlay != null)
            {
                Color burn = burnOverlay.color;
                burn.a = 0f;
                burnOverlay.color = burn;
            }

            if (qHoldGroup != null)
                qHoldGroup.alpha = 0f;
            if (qHoldFill != null)
                qHoldFill.fillAmount = 0f;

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
            visible = visible && !_majorConsumed;

            if (hudCanvas != null)
            {
                // Never cancel the burn fade during Update().
                if (!visible)
                    hudCanvas.alpha = 0f;
                else if (!_isBurning)
                    hudCanvas.alpha = 1f;

                hudCanvas.interactable = false;
                hudCanvas.blocksRaycasts = false;
            }

            // Optional backing must belong ONLY to MajorCardHUD.
            // Do not assign TarotDock's CanvasGroup here: it also contains Minor.
            if (tarotHolderBacking != null)
            {
                tarotHolderBacking.alpha = visible ? 1f : 0f;
                tarotHolderBacking.interactable = false;
                tarotHolderBacking.blocksRaycasts = false;
            }
        }
        
        private void UpdateSelectedMajorArtwork(RunState run)
        {
            if (run == null || cardArtwork == null)
                return;

            Sprite selectedSprite = null;

            if (run.majorCardID == "WheelOfFortune")
            {
                selectedSprite = wheelOfFortuneSprite;
            }
            else if (run.majorCardID == "TheDevil")
            {
                selectedSprite = devilSprite;
            }

            if (selectedSprite != null &&
                cardArtwork.sprite != selectedSprite)
            {
                cardArtwork.sprite = selectedSprite;
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip);
        }
    }
}
