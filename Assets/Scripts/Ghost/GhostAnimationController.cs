
using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.AI;

namespace LuckyNumber
{
    [RequireComponent(typeof(GhostAI))]
    [RequireComponent(typeof(NavMeshAgent))]
    public class GhostAnimationController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GhostAI ghostAI;
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private Animator ghostAnimator;
        [SerializeField] private GameObject playerCapsule;

        [Header("Locomotion")]
        [SerializeField, Range(0.01f, 0.5f)]
        private float movementDamping = 0.15f;

        [SerializeField] private float idleCutoff = 0.08f;

        [Header("Attack")]
        [SerializeField, Min(0.1f)]
        private float attackDuration = 1.2f;

        [SerializeField, Min(0f)]
        private float attackTurnSpeed = 540f;

        private static readonly int MoveSpeedHash =
            Animator.StringToHash("MoveSpeed");

        private static readonly int AttackHash =
            Animator.StringToHash("Attack");

        private bool _isAttacking;
        private Coroutine _attackCoroutine;

        public bool IsAttacking => _isAttacking;

        private void Awake()
        {
            if (ghostAI == null)
                ghostAI = GetComponent<GhostAI>();

            if (agent == null)
                agent = GetComponent<NavMeshAgent>();

            if (ghostAnimator == null)
            {
                ghostAnimator =
                    GetComponentInChildren<Animator>(true);
            }

            if (ghostAnimator == null)
            {
                Debug.LogError(
                    "[GHOST ANIMATION] Animator missing!",
                    this);
                enabled = false;
                return;
            }

            ghostAnimator.applyRootMotion = false;
        }

        private void OnEnable()
        {
            GameEvents.RunGenerated += OnRunGenerated;
        }

        private void OnDisable()
        {
            GameEvents.RunGenerated -= OnRunGenerated;

            if (_attackCoroutine != null)
            {
                StopCoroutine(_attackCoroutine);
                _attackCoroutine = null;
            }

            _isAttacking = false;
        }

        private void OnRunGenerated(RunState run)
        {
            if (_attackCoroutine != null)
            {
                StopCoroutine(_attackCoroutine);
                _attackCoroutine = null;
            }

            _isAttacking = false;

            if (agent != null &&
                agent.enabled &&
                agent.isOnNavMesh)
            {
                agent.updateRotation = true;
            }

            if (ghostAnimator != null)
            {
                ghostAnimator.ResetTrigger(AttackHash);
                ghostAnimator.SetFloat(MoveSpeedHash, 0f);
            }
        }

        private void Update()
        {
            if (ghostAnimator == null ||
                !ghostAnimator.isActiveAndEnabled)
                return;

            if (_isAttacking)
            {
                FacePlayer();

                ghostAnimator.SetFloat(
                    MoveSpeedHash, 0f);

                return;
            }

            float speed = CalculateMovementSpeed();

            ghostAnimator.SetFloat(
                MoveSpeedHash,
                speed,
                movementDamping,
                Time.deltaTime);
        }

        private float CalculateMovementSpeed()
        {
            if (ghostAI == null ||
                agent == null ||
                !agent.enabled ||
                !agent.isOnNavMesh)
                return 0f;

            RunState run = GameRunManager.Run;

            if (run == null ||
                (run.Phase != RunPhase.Haunting &&
                 run.Phase != RunPhase.Exorcism))
                return 0f;

            if (ghostAI.State == GhostState.Dormant ||
                ghostAI.State == GhostState.Banished ||
                agent.isStopped)
                return 0f;

            Vector3 velocity = agent.velocity;
            velocity.y = 0f;

            float speed = velocity.magnitude;

            return speed < idleCutoff ? 0f : speed;
        }
        public bool TryCaptureAttack()
        {
            if (_isAttacking)
                return true;

            RunState run = GameRunManager.Run;

            if (run == null ||
                (run.Phase != RunPhase.Haunting &&
                 run.Phase != RunPhase.Exorcism))
                return false;

            if (ghostAnimator == null ||
                !ghostAnimator.isActiveAndEnabled)
            {
                Debug.LogWarning(
                    "[GHOST ANIMATION] Attack Animator unavailable.");
                return false;
            }

            _isAttacking = true;

            if (agent != null &&
                agent.enabled &&
                agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
                agent.updateRotation = false;
            }
            FreezePlayer();

            FacePlayer();

            ghostAnimator.SetFloat(MoveSpeedHash, 0f);
            ghostAnimator.ResetTrigger(AttackHash);
            ghostAnimator.SetTrigger(AttackHash);

            Debug.Log("[GHOST ANIMATION] Attack started.");

            _attackCoroutine =
                StartCoroutine(CompleteAttack());

            return true;
        }

        private void FreezePlayer()
        {
            if (playerCapsule == null)
            {
                Debug.LogWarning(
                    "[GHOST ANIMATION] PlayerCapsule not assigned.");
                return;
            }

            FirstPersonController fps =
                playerCapsule.GetComponentInChildren<
                    FirstPersonController>(true);

            if (fps != null)
                fps.enabled = false;

            StarterAssetsInputs inputs =
                playerCapsule.GetComponentInChildren<
                    StarterAssetsInputs>(true);

            if (inputs != null)
            {
                inputs.MoveInput(Vector2.zero);
                inputs.LookInput(Vector2.zero);
                inputs.cursorInputForLook = false;
            }

            OmenPlayerInteractor interactor =
                playerCapsule.GetComponentInChildren<
                    OmenPlayerInteractor>(true);

            if (interactor != null)
                interactor.enabled = false;
        }

        private void FacePlayer()
        {
            if (playerCapsule == null)
                return;

            Vector3 direction =
                playerCapsule.transform.position -
                transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
                return;

            Quaternion target =
                Quaternion.LookRotation(direction);

            transform.rotation =
                Quaternion.RotateTowards(
                    transform.rotation,
                    target,
                    attackTurnSpeed * Time.deltaTime);
        }

        private IEnumerator CompleteAttack()
        {

            yield return new WaitForSecondsRealtime(
                attackDuration);

            _attackCoroutine = null;

            RunState run = GameRunManager.Run;

            if (run != null &&
                (run.Phase == RunPhase.Haunting ||
                 run.Phase == RunPhase.Exorcism))
            {
                Debug.Log(
                    "[GHOST ANIMATION] Attack finished. Player caught.");

                GameEvents.RaisePlayerCaught();
            }

            _isAttacking = false;
        }
    }
}
