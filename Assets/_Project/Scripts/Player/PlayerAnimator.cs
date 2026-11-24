using UnityEngine;

namespace ShadowBlade.Player
{
    /// <summary>
    /// PlayerMovement, PlayerCombat ve PlayerRespawn durumunu okuyup Animator'da
    /// uygun durumu oynatır. Oyun mantığına dokunmaz; yalnızca görseli günceller.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int RunState = Animator.StringToHash("Run");
        private static readonly int JumpState = Animator.StringToHash("Jump");
        private static readonly int FallState = Animator.StringToHash("Fall");
        private static readonly int DashState = Animator.StringToHash("Dash");
        private static readonly int AttackState = Animator.StringToHash("Attack");
        private static readonly int JumpAttackState = Animator.StringToHash("JumpAttack");
        private static readonly int ThrowState = Animator.StringToHash("Throw");
        private static readonly int JumpThrowState = Animator.StringToHash("JumpThrow");
        private static readonly int DeadState = Animator.StringToHash("Dead");

        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private PlayerRespawn respawn;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private Animator animator;

        [Tooltip("Bu yatay hızın altında karakter duruyor sayılır.")]
        [SerializeField, Min(0f)] private float runThreshold = 0.2f;

        private int currentState;
        private int lastActionId = -1;

        private void Reset()
        {
            movement = GetComponent<PlayerMovement>();
            combat = GetComponent<PlayerCombat>();
            respawn = GetComponent<PlayerRespawn>();
            body = GetComponent<Rigidbody2D>();
            animator = GetComponentInChildren<Animator>();
        }

        private void Awake()
        {
            if (movement == null || body == null || animator == null)
            {
                Debug.LogError("PlayerAnimator: Movement, Body ve Animator alanlarını atayın.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            Vector2 velocity = body.linearVelocity;
            int next;
            bool restart = false;

            if (respawn != null && respawn.IsDead)
                next = DeadState;
            else if (movement.IsDashing)
                next = DashState;
            else if (combat != null && combat.CurrentAction != PlayerAction.None)
            {
                bool air = combat.ActionIsAerial;
                next = combat.CurrentAction == PlayerAction.Attack
                    ? (air ? JumpAttackState : AttackState)
                    : (air ? JumpThrowState : ThrowState);
                restart = combat.ActionId != lastActionId;
                lastActionId = combat.ActionId;
            }
            else if (!movement.IsGrounded)
                next = velocity.y > 0f ? JumpState : FallState;
            else
                next = Mathf.Abs(velocity.x) > runThreshold ? RunState : IdleState;

            if (next == currentState && !restart)
                return;

            currentState = next;
            animator.Play(next, 0, 0f);
        }
    }
}
