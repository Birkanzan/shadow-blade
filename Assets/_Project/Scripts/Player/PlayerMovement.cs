using System.Collections.Generic;
using UnityEngine;

namespace ShadowBlade.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputReader))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [Header("Bileşen referansları")]
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private SpriteRenderer characterSprite;
        [SerializeField] private Transform groundCheck;

        [Header("Hareket")]
        [SerializeField, Min(0f)] private float moveSpeed = 8f;
        [Tooltip("Zıplamada doğrudan atanan dikey hız (birim/saniye).")]
        [SerializeField, Min(0f)] private float jumpForce = 14f;
        [SerializeField] private bool spriteFacesRight = true;

        [Header("Yatay hızlanma / yavaşlama (birim/saniye²)")]
        [SerializeField, Min(0f)] private float groundAcceleration = 120f;
        [SerializeField, Min(0f)] private float groundDeceleration = 160f;
        [SerializeField, Min(0f)] private float airAcceleration = 80f;
        [SerializeField, Min(0f)] private float airDeceleration = 100f;

        [Header("Dash")]
        [SerializeField, Min(0f)] private float dashSpeed = 16f;
        [SerializeField, Min(0f)] private float dashDuration = 0.16f;
        [Tooltip("Dash başlangıcından itibaren yeni dash için bekleme süresi (saniye).")]
        [SerializeField, Min(0f)] private float dashCooldown = 0.45f;

        [Header("Zıplama toleransları (saniye)")]
        [SerializeField, Min(0f)] private float coyoteTime = 0.12f;
        [SerializeField, Min(0f)] private float jumpBufferTime = 0.12f;

        [Header("Tek yönlü platformdan inme")]
        [Tooltip("Aşağı + zıpla ile platformdan inerken çarpışmanın kapalı kaldığı süre.")]
        [SerializeField, Min(0.05f)] private float dropThroughTime = 0.35f;
        [SerializeField] private Collider2D bodyCollider;

        [Header("Zemin kontrolü")]
        [SerializeField, Min(0.01f)] private float groundCheckRadius = 0.15f;
        [SerializeField] private LayerMask groundLayer;

        private readonly JumpTiming jumpTiming = new JumpTiming();
        private readonly List<Collider2D> groundHits = new List<Collider2D>();
        private int dashStepsRemaining;
        private int dashCooldownStepsRemaining;
        private float dashDirection;
        private int knockbackStepsRemaining;
        private Collider2D groundCollider;
        private Collider2D droppingThrough;
        private float dropUntil;

        public bool IsGrounded { get; private set; }
        public bool IsFacingRight { get; private set; } = true;
        public bool IsDashing => dashStepsRemaining > 0;
        public bool IsKnockedBack => knockbackStepsRemaining > 0;

        /// <summary>
        /// Hasar alındığında oyuncuyu iter. Süre boyunca yatay kontrol ve dash devre dışıdır;
        /// yerçekimi çalışmaya devam eder.
        /// </summary>
        public void ApplyKnockback(Vector2 velocity, float duration)
        {
            if (!isActiveAndEnabled)
                return;
            dashStepsRemaining = 0;
            knockbackStepsRemaining = Mathf.Max(1, Mathf.CeilToInt(duration / Time.fixedDeltaTime));
            body.linearVelocity = velocity;
            IsGrounded = false;
        }

        private void Reset()
        {
            body = GetComponent<Rigidbody2D>();
            input = GetComponent<PlayerInputReader>();
            characterSprite = GetComponentInChildren<SpriteRenderer>();
        }

        private void Awake()
        {
            if (body == null || body.gameObject != gameObject || input == null ||
                characterSprite == null || groundCheck == null || groundLayer.value == 0)
            {
                Debug.LogError("PlayerMovement: Rigidbody2D, Input, Sprite, Ground Check ve Ground Layer alanlarını kontrol edin. Rigidbody2D aynı nesnede olmalıdır.", this);
                enabled = false;
                return;
            }
            if (bodyCollider == null)
                bodyCollider = GetComponent<Collider2D>();
            // Hızlı düşüşte ince platformların içinden geçmesin, kamera takibi titremesin.
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            UpdateFacing(1f);
        }

        private void OnDisable()
        {
            jumpTiming.Reset();
            IsGrounded = false;
            dashStepsRemaining = 0;
            dashCooldownStepsRemaining = 0;
            knockbackStepsRemaining = 0;
            EndDropThrough();
            if (input != null)
            {
                input.ConsumeJumpPress(out _);
                input.ConsumeDashPress();
            }
        }

        private void FixedUpdate()
        {
            if (droppingThrough != null && Time.time >= dropUntil)
                EndDropThrough();
            IsGrounded = CheckGrounded() && body.linearVelocity.y <= 0f;

            if (knockbackStepsRemaining > 0)
            {
                // Geri tepme sırasında giriş yok sayılır; basışlar biriktirilmez.
                knockbackStepsRemaining--;
                input.ConsumeJumpPress(out _);
                input.ConsumeDashPress();
                return;
            }

            bool jumpPressed = input.ConsumeJumpPress(out double pressedAt);
            float horizontal = input.Horizontal;

            // Aşağı + zıpla: tek yönlü platformdan aşağı in.
            if (jumpPressed && IsGrounded && input.Vertical < -0.5f &&
                groundCollider != null && groundCollider.usedByEffector && bodyCollider != null)
            {
                droppingThrough = groundCollider;
                dropUntil = Time.time + dropThroughTime;
                Physics2D.IgnoreCollision(bodyCollider, droppingThrough, true);
                IsGrounded = false;
                jumpPressed = false;
                jumpTiming.Reset();
            }
            Vector2 velocity = body.linearVelocity;
            UpdateDashState(horizontal);

            if (IsDashing)
            {
                velocity.x = dashDirection * dashSpeed;
            }
            else
            {
                float targetSpeed = horizontal * moveSpeed;
                bool slowingDown = Mathf.Abs(targetSpeed) < Mathf.Abs(velocity.x) &&
                    targetSpeed * velocity.x >= 0f;
                float acceleration = IsGrounded ? groundAcceleration : airAcceleration;
                float deceleration = IsGrounded ? groundDeceleration : airDeceleration;
                float speedChangeRate = slowingDown ? deceleration : acceleration;
                velocity.x = Mathf.MoveTowards(velocity.x, targetSpeed,
                    speedChangeRate * Time.fixedDeltaTime);
            }

            if (jumpTiming.Step(IsGrounded, Time.timeAsDouble, coyoteTime, jumpBufferTime,
                    jumpPressed, pressedAt))
            {
                velocity.y = jumpForce;
                IsGrounded = false;
            }

            body.linearVelocity = velocity;
            UpdateFacing(IsDashing ? dashDirection : horizontal);
        }

        private void UpdateDashState(float horizontal)
        {
            if (dashStepsRemaining > 0)
                dashStepsRemaining--;
            if (dashCooldownStepsRemaining > 0)
                dashCooldownStepsRemaining--;

            // Her basış tüketilir; dash veya bekleme sırasında yeni istek saklanmaz.
            bool dashPressed = input.ConsumeDashPress();
            if (!dashPressed || IsDashing || dashCooldownStepsRemaining > 0 ||
                dashSpeed <= 0f || dashDuration <= 0f)
                return;

            dashDirection = horizontal != 0f ? Mathf.Sign(horizontal) : (IsFacingRight ? 1f : -1f);
            // Süreleri yukarı yuvarlamak, kayan nokta sayaçlarının fazladan adım üretmesini önler.
            dashStepsRemaining = Mathf.CeilToInt(dashDuration / Time.fixedDeltaTime);
            dashCooldownStepsRemaining = Mathf.CeilToInt(dashCooldown / Time.fixedDeltaTime);
        }

        private bool CheckGrounded()
        {
            var filter = new ContactFilter2D();
            filter.SetLayerMask(groundLayer);
            filter.useTriggers = false;
            groundHits.Clear();
            groundCollider = null;
            Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, filter, groundHits);

            foreach (Collider2D hit in groundHits)
            {
                if (hit.attachedRigidbody == body)
                    continue;
                // Tek yönlü platformun içinden geçerken zemin sayılmaz; yalnızca üstündeyken.
                if (hit.usedByEffector && groundCheck.position.y < hit.bounds.max.y - 0.2f)
                    continue;
                if (hit == droppingThrough)
                    continue;
                groundCollider = hit;
                return true;
            }
            return false;
        }

        private void EndDropThrough()
        {
            if (droppingThrough != null && bodyCollider != null)
                Physics2D.IgnoreCollision(bodyCollider, droppingThrough, false);
            droppingThrough = null;
        }

        private void UpdateFacing(float horizontal)
        {
            if (horizontal == 0f)
                return;
            IsFacingRight = horizontal > 0f;
            characterSprite.flipX = IsFacingRight != spriteFacesRight;
        }

        private void OnDrawGizmosSelected()
        {
            if (groundCheck == null)
                return;
            Gizmos.color = IsGrounded ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
