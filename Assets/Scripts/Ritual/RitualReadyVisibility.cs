using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    public class RitualReadyVisibility : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text readyMessage;
        [SerializeField] private Image ritualBackground;

        private bool _hidden;
        private bool _previousEnabled;

        private void Awake()
        {
            if (ritualBackground != null)
            {
                ritualBackground.enabled = false;
            }
        }

        private void LateUpdate()
        {
            RunState run = GameRunManager.Run;

            bool isExorcising =
                run != null &&
                run.Phase == RunPhase.Exorcism;

            // Background appears only during exorcism.
            if (ritualBackground != null)
            {
                ritualBackground.enabled = isExorcising;
            }

            // Hide the redundant ready message during exorcism.
            if (readyMessage == null)
                return;

            if (isExorcising)
            {
                if (!_hidden)
                {
                    _previousEnabled = readyMessage.enabled;
                    _hidden = true;
                }

                readyMessage.enabled = false;
            }
            else if (_hidden)
            {
                RestoreMessage();
            }
        }

        private void OnDisable()
        {
            // Ensure the ritual background does not stay visible.
            if (ritualBackground != null)
                ritualBackground.enabled = false;

            RestoreMessage();
        }

        private void RestoreMessage()
        {
            if (!_hidden)
                return;

            if (readyMessage != null)
                readyMessage.enabled = _previousEnabled;

            _hidden = false;
        }
    }
}