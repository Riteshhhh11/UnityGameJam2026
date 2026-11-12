using UnityEngine;

namespace LuckyNumber
{
    [RequireComponent(typeof(CanvasGroup))]
    public class FateToastAnimation : MonoBehaviour
    {
        [Header("Animation")]
        [SerializeField] private float lifetime = 4f;
        [SerializeField] private float fadeIn = 0.25f;
        [SerializeField] private float fadeOut = 0.45f;
        [SerializeField] private float slideDistance = 12f;

        private CanvasGroup _canvasGroup;
        private RectTransform _rect;
        private Vector2 _basePosition;
        private float _startTime;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _rect = GetComponent<RectTransform>();
            _basePosition = _rect.anchoredPosition;
        }

        private void OnEnable()
        {
            _startTime = Time.time;

            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            _rect.anchoredPosition =
                _basePosition + Vector2.up * slideDistance;
        }

        private void Update()
        {
            float elapsed = Time.time - _startTime;

            float inAlpha = Mathf.Clamp01(
                elapsed / Mathf.Max(0.01f, fadeIn));

            float outAlpha = Mathf.Clamp01(
                (lifetime - elapsed) /
                Mathf.Max(0.01f, fadeOut));

            _canvasGroup.alpha =
                Mathf.Min(inAlpha, outAlpha);

            float moveProgress = Mathf.SmoothStep(
                0f, 1f, inAlpha);

            _rect.anchoredPosition = Vector2.Lerp(
                _basePosition + Vector2.up * slideDistance,
                _basePosition,
                moveProgress);
        }

        private void OnDisable()
        {
            if (_rect != null)
                _rect.anchoredPosition = _basePosition;
        }
    }
}