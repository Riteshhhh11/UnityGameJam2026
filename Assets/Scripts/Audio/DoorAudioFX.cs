
using UnityEngine;

namespace LuckyNumber
{
    [RequireComponent(typeof(AudioSource))]
    public class DoorAudioFX : MonoBehaviour
    {
        [Header("Normal Door")]
        [SerializeField] private DoorInteractable door;
        [SerializeField] private AudioClip doorOpenClip;

        [Range(0f, 1f)]
        [SerializeField] private float openVolume = 0.65f;

        [Header("Main Exit")]
        [SerializeField] private bool isMainExit;
        [SerializeField] private AudioClip exitUnlockClip;

        [Range(0f, 1f)]
        [SerializeField] private float unlockVolume = 0.85f;
        [SerializeField] private AudioClip doorCloseClip;
        [Range(0f, 1f)]
        [SerializeField] private float closeVolume = 0.7f;

        private AudioSource _audioSource;
        private bool _wasOpen;
        private bool _initialized;
        private bool _unlockPlayed;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();

            if (door == null)
                door = GetComponent<DoorInteractable>();
        }

        private void OnEnable()
        {
            GameEvents.EscapeComplete += OnEscapeComplete;
            GameEvents.RunGenerated += OnRunGenerated;
        }

        private void OnDisable()
        {
            GameEvents.EscapeComplete -= OnEscapeComplete;
            GameEvents.RunGenerated -= OnRunGenerated;
        }

        private void Start()
        {

            if (door != null)
                _wasOpen = door.IsOpen;

            _initialized = true;
        }

        
        private void LateUpdate()
        {
            if (!_initialized || door == null)
                return;

            bool isOpen = door.IsOpen;

            if (isOpen != _wasOpen)
            {
                if (isOpen)
                {
                    PlayDoorOpen();
                }
                else
                {
                    PlayDoorClose();
                }
            }

            _wasOpen = isOpen;
        }
        private void PlayDoorClose()
        {
            if (doorCloseClip == null || _audioSource == null)
                return;

            _audioSource.PlayOneShot(
                doorCloseClip, closeVolume);
        }

        private void PlayDoorOpen()
        {
            if (doorOpenClip == null)
                return;

            _audioSource.PlayOneShot(
                doorOpenClip, openVolume);
        }

        private void OnEscapeComplete()
        {
            if (!isMainExit || _unlockPlayed)
                return;

            _unlockPlayed = true;

            if (exitUnlockClip != null)
            {
                _audioSource.PlayOneShot(
                    exitUnlockClip, unlockVolume);
            }

            Debug.Log("[DOOR AUDIO] Main exit unlocked!");
        }

        private void OnRunGenerated(RunState run)
        {
            _unlockPlayed = false;

            if (door != null)
                _wasOpen = door.IsOpen;
        }
    }
}
