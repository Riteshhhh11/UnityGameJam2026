
using StarterAssets;
using UnityEngine;

namespace LuckyNumber
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerFootsteps : MonoBehaviour
    {
        [Header("Player References")]
        [SerializeField] private FirstPersonController fpsController;
        [SerializeField] private StarterAssetsInputs playerInputs;
        [SerializeField] private PlayerHidingController hidingController;

        [Header("Audio")]
        [SerializeField] private AudioSource footstepSource;
        [SerializeField] private AudioClip[] walkClips;
        [SerializeField] private AudioClip[] sprintClips;

        [Header("Footstep Distance")]
        [SerializeField] private float walkStepDistance = 1.45f;
        [SerializeField] private float sprintStepDistance = 1.55f;

        [Header("Movement Detection")]
        [SerializeField] private float minimumMovementSpeed = 0.35f;
        [SerializeField] private float sprintSpeedMargin = 0.4f;

        [Header("Volume")]
        [Range(0f, 1f)]
        [SerializeField] private float walkVolume = 0.3f;

        [Range(0f, 1f)]
        [SerializeField] private float sprintVolume = 0.45f;

        private CharacterController _controller;

        private Vector3 _lastPosition;
        private float _distanceSinceStep;

        private bool _wasMoving;

        private int _walkIndex;
        private int _sprintIndex;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();

            if (fpsController == null)
                fpsController = GetComponent<FirstPersonController>();

            if (playerInputs == null)
                playerInputs = GetComponent<StarterAssetsInputs>();

            if (hidingController == null)
                hidingController = GetComponent<PlayerHidingController>();

            if (footstepSource == null)
                footstepSource = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            _lastPosition = transform.position;
            _distanceSinceStep = 0f;
            _wasMoving = false;
        }

        private void OnDisable()
        {
            StopFootsteps();
        }

        private void LateUpdate()
        {
            Vector3 movement =
                transform.position - _lastPosition;

            _lastPosition = transform.position;

            movement.y = 0f;

            float distance = movement.magnitude;

            if (!CanPlay() ||
                Time.deltaTime <= 0f ||
                distance > 3f)
            {
                StopFootsteps();
                return;
            }

            float speed = distance / Time.deltaTime;

            bool moving =
                playerInputs != null &&
                playerInputs.move.sqrMagnitude > 0.01f &&
                speed >= minimumMovementSpeed;

            if (!moving)
            {
                StopFootsteps();
                return;
            }

            bool sprinting = IsSprinting(speed);

            // Play the first footstep immediately
            // instead of waiting for 1.5 metres.
            if (!_wasMoving)
            {
                _wasMoving = true;
                _distanceSinceStep = 0f;

                PlayFootstep(sprinting);
                return;
            }

            _distanceSinceStep += distance;

            float stepDistance = sprinting
                ? sprintStepDistance
                : walkStepDistance;

            if (_distanceSinceStep >= stepDistance)
            {
                _distanceSinceStep -= stepDistance;
                PlayFootstep(sprinting);
            }
        }

        private bool CanPlay()
        {
            RunState run = GameRunManager.Run;

            if (run == null ||
                (run.Phase != RunPhase.Preparation &&
                 run.Phase != RunPhase.Haunting &&
                 run.Phase != RunPhase.Exorcism))
                return false;

            if (fpsController == null ||
                !fpsController.isActiveAndEnabled)
                return false;

            if (_controller == null ||
                !_controller.enabled ||
                !fpsController.Grounded)
                return false;

            if (hidingController != null &&
                hidingController.IsHidden)
                return false;

            return footstepSource != null;
        }

        private bool IsSprinting(float speed)
        {
            if (playerInputs == null || fpsController == null)
                return false;

            if (!playerInputs.sprint)
                return false;

            // Prevent sprint sounds when stamina is exhausted.
            if (fpsController.SprintSpeed <=
                fpsController.MoveSpeed + sprintSpeedMargin)
                return false;

            return speed >
                fpsController.MoveSpeed + sprintSpeedMargin;
        }

        private void PlayFootstep(bool sprinting)
        {
            AudioClip[] clips = sprinting
                ? sprintClips
                : walkClips;

            if (clips == null || clips.Length == 0)
                return;

            int index;

            if (sprinting)
            {
                index = _sprintIndex % clips.Length;
                _sprintIndex++;
            }
            else
            {
                index = _walkIndex % clips.Length;
                _walkIndex++;
            }

            AudioClip clip = clips[index];

            if (clip == null)
                return;

            // Stop the previous sound before playing another.
            // Prevents overlapping footsteps.
            footstepSource.Stop();

            // No random pitch variation.
            footstepSource.pitch = 1f;

            float volume = sprinting
                ? sprintVolume
                : walkVolume;

            footstepSource.PlayOneShot(clip, volume);
        }

        private void StopFootsteps()
        {
            if (_wasMoving && footstepSource != null)
            {
                // Immediately cuts any remaining footstep tail.
                footstepSource.Stop();
            }

            _wasMoving = false;
            _distanceSinceStep = 0f;
        }
    }
}
