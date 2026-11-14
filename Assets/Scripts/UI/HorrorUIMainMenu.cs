
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LuckyNumber
{
<<<<<<< HEAD
    public class HorrorUIMainMenu : MonoBehaviour,
=======
    public class MainMenuController : MonoBehaviour,
>>>>>>> a89e44b590122cfd5632e3bccd2d1337f210a0d7
        IPointerEnterHandler,
        IPointerExitHandler,
        ISelectHandler,
        IDeselectHandler
    {
        [SerializeField] private TMP_Text label;

        [Header("Appearance")]
        [SerializeField] private Color normalColor =
            new Color(0.9f, 0.84f, 0.78f);

        [SerializeField] private Color hoverColor =
            new Color(0.78f, 0.3f, 0.27f);

        [SerializeField] private float hoverScale = 1.07f;
        [SerializeField] private float smoothSpeed = 10f;

        private Vector3 _originalScale;
        private bool _hovered;

        private void Awake()
        {
            if (label == null)
                label = GetComponentInChildren<TMP_Text>();

            if (label != null)
            {
                _originalScale = label.transform.localScale;
                label.color = normalColor;
            }
        }

        private void Update()
        {
            if (label == null)
                return;

            float t = 1f - Mathf.Exp(
                -smoothSpeed * Time.unscaledDeltaTime);

            label.color = Color.Lerp(
                label.color,
                _hovered ? hoverColor : normalColor,
                t);

            label.transform.localScale = Vector3.Lerp(
                label.transform.localScale,
                _originalScale *
                (_hovered ? hoverScale : 1f),
                t);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            _hovered = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _hovered = false;
        }

        private void OnDisable()
        {
            _hovered = false;

            if (label != null)
            {
                label.color = normalColor;
                label.transform.localScale = _originalScale;
            }
        }
    }
}
