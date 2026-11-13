
using UnityEngine;
using UnityEngine.AI;

namespace LuckyNumber
{
    [DefaultExecutionOrder(100)]
    public class GhostStrideSync : MonoBehaviour
    {
        [Header("Existing Components")]
        [SerializeField] private GhostAI ghostAI;
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private Animator ghostAnimator;

        [Header("Animation State")]
        [SerializeField] private string locomotionTag =
            "Locomotion";

        [Header("Animation Speed Calibration")]
        [Tooltip("World speed matching the walk animation at 1x playback.")]
        [SerializeField, Min(0.1f)]
        private float walkReferenceSpeed = 1.6f;

        [Tooltip("World speed matching the run animation at 1x playback.")]
        [SerializeField, Min(0.1f)]
        private float runReferenceSpeed = 2.7f;

        [Header("Smoothing")]
        [SerializeField, Min(0.1f)]
        private float smoothing = 9f;

        [SerializeField]
        private Vector2 playbackLimits =
            new Vector2(0.65f, 1.8f);

        [SerializeField, Min(0f)]
        private float idleThreshold = 0.08f;

        private void Awake()
        {
            if (agent == null)
                agent = GetComponent<NavMeshAgent>();

            if (ghostAI == null)
                ghostAI = GetComponent<GhostAI>();

            if (ghostAnimator == null)
                ghostAnimator =
                    GetComponentInChildren<Animator>(true);
        }

        private void LateUpdate()
        {
            if (agent == null ||
                ghostAnimator == null ||
                !ghostAnimator.isActiveAndEnabled ||
                !agent.isOnNavMesh)
            {
                ResetPlayback();
                return;
            }

            AnimatorStateInfo state =
                ghostAnimator.GetCurrentAnimatorStateInfo(0);

            // Never modify attack or other special animations.
            if (!state.IsTag(locomotionTag) ||
                ghostAnimator.IsInTransition(0))
            {
                ResetPlayback();
                return;
            }

            // Actual horizontal movement, not requested speed.
            Vector3 velocity = agent.velocity;
            velocity.y = 0f;

            float movementSpeed = velocity.magnitude;

            bool chasing =
                ghostAI != null &&
                (ghostAI.State == GhostState.Hunt ||
                 ghostAI.State == GhostState.Assault);

            float referenceSpeed = chasing
                ? runReferenceSpeed
                : walkReferenceSpeed;

            float targetPlayback = 1f;

            if (!agent.isStopped &&
                movementSpeed > idleThreshold)
            {
                targetPlayback =
                    movementSpeed /
                    Mathf.Max(0.1f, referenceSpeed);

                targetPlayback = Mathf.Clamp(
                    targetPlayback,
                    Mathf.Min(
                        playbackLimits.x,
                        playbackLimits.y),
                    Mathf.Max(
                        playbackLimits.x,
                        playbackLimits.y));
            }

            float blend =
                1f - Mathf.Exp(
                    -smoothing * Time.deltaTime);

            ghostAnimator.speed = Mathf.Lerp(
                ghostAnimator.speed,
                targetPlayback,
                blend);
        }

        private void ResetPlayback()
        {
            if (ghostAnimator != null)
                ghostAnimator.speed = 1f;
        }

        private void OnDisable()
        {
            ResetPlayback();
        }
    }
}
