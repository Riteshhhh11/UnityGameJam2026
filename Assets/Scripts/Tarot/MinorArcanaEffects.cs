using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LuckyNumber
{
    public enum MinorEffectPair
    {
        Insight,
        Stillness,
        Focus,
        Warmth,
        Clarity,
        Resolve
    }

    [DefaultExecutionOrder(-50)]
    public sealed class MinorArcanaEffects : MonoBehaviour
    {
        [Header("Player and World")]
        [SerializeField] private Transform player;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private PlayerStamina stamina;
        [SerializeField] private Transform ritualAltar;
        [SerializeField] private OmenInteractable[] omens =
            new OmenInteractable[9];

        [Header("Existing Lights and Audio")]
        [SerializeField] private Light flashlight;
        [SerializeField] private Light[] peripheralLights;
        [SerializeField] private AudioSource ambientWhispers;

        [Header("Existing HUD Objects")]
        [SerializeField] private TMP_Text pairAnnouncement;
        [SerializeField] private TMP_Text compassText;
        [SerializeField] private CanvasGroup vignetteOverlay;
        [SerializeField] private RectTransform hudCanvasRect;
        [SerializeField] private RectTransform insightMarker;

        [Header("Optional Card Flip UI")]
        [SerializeField] private RectTransform cardFlipVisual;

        private readonly List<MinorEffectPair> _deck =
            new List<MinorEffectPair>(6);

        private readonly HashSet<int> _awardedOmenIds =
            new HashSet<int>();

        private int _drawIndex;
        private bool _configured;

        private float _insightUntil;
        private float _flickerUntil;
        private float _stillnessUntil;
        private float _vignetteUntil;
        private bool _focusReady;
        private float _whisperUntil;
        private float _clarityUntil;
        private float _dimUntil;
        private float _resolveUntil;
        private float _breathingUntil;
        private float _announcementUntil;
        private float _cardFlipStarted;
        private float _cardFlipUntil;

        private float _flashlightBaseIntensity;
        private float _whisperBaseVolume;
        private float[] _lightBaseIntensities;

        private bool _flashlightCaptured;
        private bool _whisperCaptured;
        private bool _dimCaptured;

        private float _defaultVignetteAlpha;
        private Vector3 _cardOriginalScale;

        public bool FocusReady => _focusReady;

        public int RemainingPairs =>
            Mathf.Max(0, 3 - _drawIndex);

        private void Awake()
        {
            if (vignetteOverlay != null)
            {
                _defaultVignetteAlpha =
                    vignetteOverlay.alpha;
            }

            if (cardFlipVisual != null)
            {
                _cardOriginalScale =
                    cardFlipVisual.localScale;
            }

            ResetVisuals();
        }

        private void OnEnable()
        {
            GameEvents.RunGenerated += OnRunGenerated;
            GameEvents.OfferingAccepted += OnOfferingAccepted;
            GameEvents.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            GameEvents.RunGenerated -= OnRunGenerated;
            GameEvents.OfferingAccepted -= OnOfferingAccepted;
            GameEvents.PhaseChanged -= OnPhaseChanged;

            ClearEffects();
        }

        private void OnRunGenerated(RunState run)
        {
            if (run == null)
                return;

            ClearEffects();

            _awardedOmenIds.Clear();
            _drawIndex = 0;
            _deck.Clear();

            _deck.Add(MinorEffectPair.Insight);
            _deck.Add(MinorEffectPair.Stillness);
            _deck.Add(MinorEffectPair.Focus);
            _deck.Add(MinorEffectPair.Warmth);
            _deck.Add(MinorEffectPair.Clarity);
            _deck.Add(MinorEffectPair.Resolve);

            // Seeded shuffle: three different pairs
            // are selected from the six.
            var rng = new System.Random(
                unchecked(run.seed ^ 0x26AD519));

            for (int i = _deck.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);

                MinorEffectPair temp = _deck[i];
                _deck[i] = _deck[j];
                _deck[j] = temp;
            }

            _configured = true;

            if (stamina != null)
            {
                stamina.ResetForRun();
            }

            Debug.Log(
                $"[MINOR] Pair order: " +
                $"{_deck[0]}, {_deck[1]}, {_deck[2]} " +
                "(3 unique pairs this run)");
        }

        private void OnOfferingAccepted(int omenId)
        {
            RunState run = GameRunManager.Run;

            if (!_configured ||
                run == null ||
                (run.Phase != RunPhase.Haunting &&
                 run.Phase != RunPhase.Exorcism) ||
                _drawIndex >= 3 ||
                !_awardedOmenIds.Add(omenId))
            {
                return;
            }

            MinorEffectPair pair = _deck[_drawIndex++];

            ActivatePair(pair);

            Debug.Log(
                $"[MINOR] Accepted omen {omenId} -> " +
                $"{pair} (pair {_drawIndex}/3)");
        }

        private void ActivatePair(MinorEffectPair pair)
        {
            float now = Time.time;

            string blessing;
            string drawback;

            switch (pair)
            {
                case MinorEffectPair.Insight:
                    _insightUntil = now + 6f;
                    _flickerUntil = now + 6f;

                    if (flashlight != null)
                    {
                        _flashlightBaseIntensity =
                            flashlight.intensity;

                        _flashlightCaptured = true;
                    }

                    blessing =
                        "Nearest uninspected omen marked for 6s";

                    drawback =
                        "Flashlight flickers for 6s";
                    break;

                case MinorEffectPair.Stillness:
                    _stillnessUntil = now + 10f;
                    _vignetteUntil = now + 8f;

                    blessing =
                        "Sprint footsteps silent for 10s";

                    drawback =
                        "Vision vignette for 8s";
                    break;

                case MinorEffectPair.Focus:
                    _focusReady = true;
                    _whisperUntil = now + 12f;

                    if (ambientWhispers != null)
                    {
                        _whisperBaseVolume =
                            ambientWhispers.volume;

                        _whisperCaptured = true;
                    }

                    blessing =
                        "Next omen inspection is instant";

                    drawback =
                        "Whispers louder for 12s";
                    break;

                case MinorEffectPair.Warmth:
                    if (stamina != null)
                    {
                        stamina.Refill();
                    }

                    if (player != null)
                    {
                        GameEvents.RaiseNoiseEmitted(
                            player.position, 4f);
                    }

                    blessing = "Stamina refilled";

                    drawback =
                        "A faint 4m noise attracts investigation";
                    break;

                case MinorEffectPair.Clarity:
                    _clarityUntil = now + 5f;
                    _dimUntil = now + 10f;

                    CapturePeripheralLights();

                    blessing = "Altar compass for 5s";

                    drawback =
                        "Peripheral lights dim for 10s";
                    break;

                case MinorEffectPair.Resolve:
                    _resolveUntil = now + 12f;
                    _breathingUntil = now + 12f;

                    blessing =
                        "Stamina drain reduced 40% for 12s";

                    drawback =
                        "Breathing adds 2m hearing range for 12s";
                    break;

                default:
                    return;
            }

            // Announce the activated pair.
            if (pairAnnouncement != null)
            {
             
                pairAnnouncement.text =
                    $"<size=23><b><color=#E4C990>" +
                    $"{pair.ToString().ToUpperInvariant()}" +
                    "</color></b></size>\n" +
                    $"<color=#A8D8B0>+ {blessing}</color>\n" +
                    $"<color=#DAA0A0>- {drawback}</color>";
                pairAnnouncement.gameObject.SetActive(true);
            }

            _announcementUntil = now + 6f;

            // Optional existing UI image flip animation.
            _cardFlipStarted = now;
            _cardFlipUntil = now + 0.6f;

            if (cardFlipVisual != null)
            {
                cardFlipVisual.gameObject.SetActive(true);
            }
        }

        private void CapturePeripheralLights()
        {
            if (peripheralLights == null)
                return;

            _lightBaseIntensities =
                new float[peripheralLights.Length];

            for (int i = 0; i < peripheralLights.Length; i++)
            {
                _lightBaseIntensities[i] =
                    peripheralLights[i] != null
                        ? peripheralLights[i].intensity
                        : 0f;
            }

            _dimCaptured = true;
        }

        public void ConsumeFocus()
        {
            if (!_focusReady)
                return;

            _focusReady = false;

            Debug.Log(
                "[MINOR] Focus: instant inspection consumed");
        }

        private void Update()
        {
            float now = Time.time;

            // Update temporary player abilities.
            if (stamina != null)
            {
                stamina.SilentSprint =
                    now < _stillnessUntil;

                stamina.DrainMultiplier =
                    now < _resolveUntil ? 0.6f : 1f;

                stamina.ExtraHearingRadius =
                    now < _breathingUntil ? 2f : 0f;
            }

            UpdateInsight(now);
            UpdateClarity(now);

            // Stillness drawback.
            if (vignetteOverlay != null)
            {
                vignetteOverlay.alpha =
                    now < _vignetteUntil
                        ? 0.25f
                        : _defaultVignetteAlpha;
            }

            // Insight drawback: flashlight flicker.
            if (flashlight != null && _flashlightCaptured)
            {
                if (now < _flickerUntil)
                {
                    float pulse =
                        Mathf.PerlinNoise(now * 33f, 7.5f);

                    flashlight.intensity =
                        _flashlightBaseIntensity *
                        Mathf.Lerp(0.15f, 1f, pulse);
                }
                else
                {
                    flashlight.intensity =
                        _flashlightBaseIntensity;

                    _flashlightCaptured = false;
                }
            }

            // Focus drawback: louder whispers.
            if (ambientWhispers != null && _whisperCaptured)
            {
                if (now < _whisperUntil)
                {
                    ambientWhispers.volume = Mathf.Min(
                        1f,
                        _whisperBaseVolume * 1.7f + 0.05f);
                }
                else
                {
                    ambientWhispers.volume =
                        _whisperBaseVolume;

                    _whisperCaptured = false;
                }
            }

            // Clarity drawback: dim existing lights.
            if (_dimCaptured && peripheralLights != null)
            {
                bool dim = now < _dimUntil;

                for (int i = 0; i < peripheralLights.Length; i++)
                {
                    if (peripheralLights[i] != null)
                    {
                        peripheralLights[i].intensity =
                            _lightBaseIntensities[i] *
                            (dim ? 0.6f : 1f);
                    }
                }

                if (!dim)
                {
                    _dimCaptured = false;
                }
            }

            // Hide pair announcement when finished.
            if (pairAnnouncement != null &&
                now >= _announcementUntil &&
                pairAnnouncement.gameObject.activeSelf)
            {
                pairAnnouncement.gameObject.SetActive(false);
            }

            // Optional card flip UI.
            if (cardFlipVisual != null)
            {
                bool flipping = now < _cardFlipUntil;

                if (cardFlipVisual.gameObject.activeSelf != flipping)
                {
                    cardFlipVisual.gameObject.SetActive(flipping);
                }

                if (flipping)
                {
                    float t = Mathf.Clamp01(
                        (now - _cardFlipStarted) / 0.6f);

                    float x = Mathf.Max(
                        0.06f,
                        Mathf.Abs(Mathf.Cos(t * Mathf.PI)));

                    cardFlipVisual.localScale = new Vector3(
                        _cardOriginalScale.x * x,
                        _cardOriginalScale.y,
                        _cardOriginalScale.z);
                }
            }
        }

        // Insight: screen-space marker toward nearest omen.
        private void UpdateInsight(float now)
        {
            if (insightMarker == null)
                return;

            OmenInteractable target =
                now < _insightUntil
                    ? GetNearestUninspected()
                    : null;

            bool show =
                target != null &&
                playerCamera != null &&
                hudCanvasRect != null;

            if (insightMarker.gameObject.activeSelf != show)
            {
                insightMarker.gameObject.SetActive(show);
            }

            if (!show)
                return;

            Vector3 viewport =
                playerCamera.WorldToViewportPoint(
                    target.transform.position + Vector3.up);

            if (viewport.z <= 0f)
            {
                viewport.x = 1f - viewport.x;
                viewport.y = 1f - viewport.y;
            }

            float x =
                Mathf.Clamp(viewport.x, 0.08f, 0.92f) *
                Screen.width;

            float y =
                Mathf.Clamp(viewport.y, 0.12f, 0.88f) *
                Screen.height;

            Canvas canvas =
                hudCanvasRect.GetComponentInParent<Canvas>();

            Camera uiCamera =
                canvas != null &&
                canvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? canvas.worldCamera
                    : null;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    hudCanvasRect,
                    new Vector2(x, y),
                    uiCamera,
                    out Vector2 local))
            {
                insightMarker.anchoredPosition = local;
            }

            float scale =
                1f + 0.2f * Mathf.Sin(now * 13f);

            insightMarker.localScale =
                new Vector3(scale, scale, 1f);
        }

        private OmenInteractable GetNearestUninspected()
        {
            if (player == null || omens == null)
                return null;

            OmenInteractable chosen = null;
            float best = float.PositiveInfinity;

            foreach (OmenInteractable omen in omens)
            {
                if (omen == null ||
                    omen.HasBeenInspected ||
                    omen.IsCollected)
                {
                    continue;
                }

                float distance =
                    (omen.transform.position -
                     player.position).sqrMagnitude;

                if (distance < best)
                {
                    best = distance;
                    chosen = omen;
                }
            }

            return chosen;
        }

        // Clarity: directional indicator toward altar.
        private void UpdateClarity(float now)
        {
            if (compassText == null)
                return;

            bool active =
                now < _clarityUntil &&
                player != null &&
                ritualAltar != null;

            if (compassText.gameObject.activeSelf != active)
            {
                compassText.gameObject.SetActive(active);
            }

            if (!active)
                return;

            Vector3 toAltar =
                ritualAltar.position - player.position;

            toAltar.y = 0f;

            Vector3 forward = player.forward;
            forward.y = 0f;

            float angle =
                Vector3.SignedAngle(
                    forward, toAltar, Vector3.up);

            string arrow;

            if (Mathf.Abs(angle) <= 45f)
            {
                arrow = "↑";
            }
            else if (Mathf.Abs(angle) >= 135f)
            {
                arrow = "↓";
            }
            else
            {
                arrow = angle > 0 ? "→" : "←";
            }

            compassText.text =
                $"ALTAR {arrow}  {toAltar.magnitude:0}m";

            compassText.alpha =
                0.75f + 0.25f * Mathf.Sin(now * 9f);
        }

        private void OnPhaseChanged(RunPhase phase)
        {
            if (phase == RunPhase.Ending ||
                phase == RunPhase.CardSelect)
            {
                ClearEffects();
            }
        }

        private void ClearEffects()
        {
            _insightUntil = 0f;
            _flickerUntil = 0f;
            _stillnessUntil = 0f;
            _vignetteUntil = 0f;

            _whisperUntil = 0f;
            _clarityUntil = 0f;
            _dimUntil = 0f;

            _resolveUntil = 0f;
            _breathingUntil = 0f;
            _announcementUntil = 0f;

            _cardFlipStarted = 0f;
            _cardFlipUntil = 0f;

            _focusReady = false;

            if (stamina != null)
            {
                stamina.SilentSprint = false;
                stamina.DrainMultiplier = 1f;
                stamina.ExtraHearingRadius = 0f;
            }

            if (flashlight != null && _flashlightCaptured)
            {
                flashlight.intensity =
                    _flashlightBaseIntensity;
            }

            _flashlightCaptured = false;

            if (ambientWhispers != null && _whisperCaptured)
            {
                ambientWhispers.volume =
                    _whisperBaseVolume;
            }

            _whisperCaptured = false;

            if (_dimCaptured &&
                peripheralLights != null &&
                _lightBaseIntensities != null)
            {
                for (int i = 0; i < peripheralLights.Length; i++)
                {
                    if (peripheralLights[i] != null)
                    {
                        peripheralLights[i].intensity =
                            _lightBaseIntensities[i];
                    }
                }
            }

            _dimCaptured = false;

            ResetVisuals();
        }

        private void ResetVisuals()
        {
            if (vignetteOverlay != null)
            {
                vignetteOverlay.alpha =
                    _defaultVignetteAlpha;
            }

            if (pairAnnouncement != null)
            {
                pairAnnouncement.gameObject.SetActive(false);
            }

            if (compassText != null)
            {
                compassText.gameObject.SetActive(false);
            }

            if (insightMarker != null)
            {
                insightMarker.gameObject.SetActive(false);
            }

            if (cardFlipVisual != null)
            {
                cardFlipVisual.localScale =
                    _cardOriginalScale;

                cardFlipVisual.gameObject.SetActive(false);
            }
        }

#if UNITY_EDITOR

        [ContextMenu("DEBUG/Print This Run's Three Pairs")]
        private void DebugPrintPairs()
        {
            if (!Application.isPlaying || !_configured)
                return;

            Debug.Log(
                $"[MINOR] This run: " +
                $"{_deck[0]}, {_deck[1]}, {_deck[2]} " +
                $"| Next index {_drawIndex}");
        }

        [ContextMenu("DEBUG/Test Insight")]
        private void DebugInsight()
        {
            if (Application.isPlaying)
                ActivatePair(MinorEffectPair.Insight);
        }

        [ContextMenu("DEBUG/Test Stillness")]
        private void DebugStillness()
        {
            if (Application.isPlaying)
                ActivatePair(MinorEffectPair.Stillness);
        }

        [ContextMenu("DEBUG/Test Focus")]
        private void DebugFocus()
        {
            if (Application.isPlaying)
                ActivatePair(MinorEffectPair.Focus);
        }

        [ContextMenu("DEBUG/Test Warmth")]
        private void DebugWarmth()
        {
            if (Application.isPlaying)
                ActivatePair(MinorEffectPair.Warmth);
        }

        [ContextMenu("DEBUG/Test Clarity")]
        private void DebugClarity()
        {
            if (Application.isPlaying)
                ActivatePair(MinorEffectPair.Clarity);
        }

        [ContextMenu("DEBUG/Test Resolve")]
        private void DebugResolve()
        {
            if (Application.isPlaying)
                ActivatePair(MinorEffectPair.Resolve);
        }

#endif
    }
}
