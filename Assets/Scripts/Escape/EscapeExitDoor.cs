using UnityEngine;

namespace LuckyNumber
{
    [DisallowMultipleComponent]
    public class EscapeExitDoor : MonoBehaviour
    {
        [Header("Door Visual")]
        [SerializeField] private Transform doorPivot;
        [SerializeField] private float openYAngle = 90f;

        private Quaternion _closedRotation;
        private bool _unlocked;

        public bool IsUnlocked => _unlocked;

        private void Awake()
        {
            if (doorPivot != null)
                _closedRotation = doorPivot.localRotation;
        }

        public void ResetForRun()
        {
            _unlocked = false;

            if (doorPivot != null)
                doorPivot.localRotation = _closedRotation;
        }

        public void UnlockAndOpen()
        {
            if (_unlocked)
                return;

            _unlocked = true;

            if (doorPivot != null)
            {
                doorPivot.localRotation =
                    _closedRotation *
                    Quaternion.Euler(0f, openYAngle, 0f);
            }

            Debug.Log("[ESCAPE] Front door unlocked.");
        }
    }
}