using UnityEngine;

namespace LuckyNumber
{
    public class DoorInteractable : MonoBehaviour
    {
        [Header("Door Settings")]
        [SerializeField] private float openAngle = 90f;
        [SerializeField] private float openDuration = 0.6f;
        [SerializeField] private bool startsOpen = false;

        private Quaternion _closedRotation;
        private Quaternion _openRotation;
        private bool _isOpen;
        private bool _fateJammed;
        
        public bool RequiresHoldToOpen =>
            _fateJammed && !_isOpen;
        public bool IsOpen => _isOpen;

        public string InteractionPrompt =>
            RequiresHoldToOpen
                ? "Hold [E] Reopen Door"
                : _isOpen
                    ? "[E] Close Door"
                    : "[E] Open Door";

        private void Awake()
        {
            // Remember the door's original rotation.
            _closedRotation = transform.localRotation;

            // Open by rotating around the local Y axis.
            _openRotation = _closedRotation *
                            Quaternion.Euler(0f, openAngle, 0f);

            _isOpen = startsOpen;

            transform.localRotation = _isOpen
                ? _openRotation
                : _closedRotation;
        }

        private void Update()
        {
            Quaternion targetRotation = _isOpen
                ? _openRotation
                : _closedRotation;

            float rotationSpeed =
                Mathf.Abs(openAngle) /
                Mathf.Max(0.01f, openDuration);

            transform.localRotation =
                Quaternion.RotateTowards(
                    transform.localRotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime
                );
        }

        public void Toggle()
        {
            _isOpen = !_isOpen;
            
            if (_isOpen)
                _fateJammed = false;

            Debug.Log(
                $"[DOOR] {name} -> " +
                (_isOpen ? "Opening" : "Closing")
            );
        }
        public void SlamFromFate()
        {
            _isOpen = false;
            _fateJammed = true;

            Debug.Log($"[DOOR] {name} slammed by fate.");
        }
    }
}