using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LuckyNumber
{
    public class WebGLCursorLock : MonoBehaviour
    {
        [SerializeField] private StarterAssetsInputs inputs;
        [SerializeField] private FirstPersonController fpsController;

        [SerializeField] private GameObject clickToResumePanel;

        [SerializeField] private bool pauseWhileUnlocked = true;

        [SerializeField, Min(0f)] private float unlockGraceSeconds = 0.25f;

#if UNITY_WEBGL && !UNITY_EDITOR
        private float _unlockedFor;
        private bool _pausedByUs;
        private float _savedTimeScale = 1f;

        private void Awake()
        {
            if (inputs == null) inputs = GetComponentInChildren<StarterAssetsInputs>(true);
            if (fpsController == null) fpsController = GetComponentInChildren<FirstPersonController>(true);
            if (clickToResumePanel != null) clickToResumePanel.SetActive(false);
        }

        private bool GameplayWantsLock =>
            inputs != null && inputs.enabled && inputs.cursorLocked &&
            fpsController != null && fpsController.enabled;

        private void Update()
        {
            if (!GameplayWantsLock)
            {
                _unlockedFor = 0f;
                Resume(false);
                return;
            }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                _unlockedFor = 0f;
                Resume(false);
                return;
            }

            // A click is the only thing a browser accepts as a reason to lock.
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                _unlockedFor = 0f;
                Resume(true);
                return;
            }

            _unlockedFor += Time.unscaledDeltaTime;
            if (_unlockedFor >= unlockGraceSeconds)
                Pause();
        }

        private void Pause()
        {
            if (clickToResumePanel != null && !clickToResumePanel.activeSelf)
            {
                clickToResumePanel.transform.SetAsLastSibling();
                clickToResumePanel.SetActive(true);
            }

            if (!pauseWhileUnlocked || _pausedByUs)
                return;

            _savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            if (inputs != null)
            {
                inputs.MoveInput(Vector2.zero);
                inputs.LookInput(Vector2.zero);
                inputs.SprintInput(false);
                inputs.JumpInput(false);
            }
            _pausedByUs = true;
        }

        private void Resume(bool force)
        {
            if (clickToResumePanel != null && clickToResumePanel.activeSelf)
                clickToResumePanel.SetActive(false);

            if (!_pausedByUs)
                return;

            // Only undo the pause we applied ourselves.
            if (Time.timeScale == 0f)
                Time.timeScale = _savedTimeScale;
            AudioListener.pause = false;
            _pausedByUs = false;
        }

        private void OnDisable()
        {
            Resume(true);
        }
#endif
    }
}
