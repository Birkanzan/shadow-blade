using ShadowBlade.Audio;
using ShadowBlade.Combat;
using UnityEngine;

namespace ShadowBlade.Player
{
    /// <summary>
    /// Oyuncunun durum değişimlerini izleyip ses çalar: zıplama, iniş, adım, dash,
    /// kılıç/kunai ve hasar. Oyun mantığına dokunmaz.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerSfx : MonoBehaviour
    {
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private PlayerRespawn respawn;
        [SerializeField] private Health health;
        [SerializeField] private Rigidbody2D body;

        [SerializeField, Min(0.05f)] private float footstepInterval = 0.3f;
        [SerializeField, Min(0f)] private float footstepMinSpeed = 1.5f;
        [Tooltip("Bundan kısa havada kalışlarda iniş sesi çalmaz.")]
        [SerializeField, Min(0f)] private float minAirTimeForLand = 0.15f;

        private bool wasGrounded = true;
        private bool wasDashing;
        private int lastActionId;
        private float airStart;
        private float nextStep;

        private void Reset()
        {
            movement = GetComponent<PlayerMovement>();
            combat = GetComponent<PlayerCombat>();
            respawn = GetComponent<PlayerRespawn>();
            health = GetComponent<Health>();
            body = GetComponent<Rigidbody2D>();
        }

        private void OnEnable()
        {
            if (health != null)
                health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            if (health != null)
                health.Damaged -= OnDamaged;
        }

        private void OnDamaged(Vector2 source)
        {
            AudioManager.Play(health.IsDead ? SfxId.PlayerDeath : SfxId.PlayerHurt);
        }

        private void Update()
        {
            if ((respawn != null && respawn.IsDead) || !movement.enabled)
            {
                wasGrounded = true;
                return;
            }

            bool grounded = movement.IsGrounded;
            Vector2 v = body.linearVelocity;

            if (wasGrounded && !grounded)
            {
                airStart = Time.time;
                if (v.y > 3f)
                    AudioManager.Play(SfxId.Jump);
            }
            else if (!wasGrounded && grounded && Time.time - airStart >= minAirTimeForLand)
            {
                AudioManager.Play(SfxId.Land);
                nextStep = Time.time + footstepInterval;
            }

            if (movement.IsDashing && !wasDashing)
                AudioManager.Play(SfxId.Dash);

            if (combat != null && combat.ActionId != lastActionId)
            {
                lastActionId = combat.ActionId;
                AudioManager.Play(combat.CurrentAction == PlayerAction.Throw ? SfxId.KunaiThrow : SfxId.SwordSwing);
            }

            if (grounded && !movement.IsDashing && Mathf.Abs(v.x) > footstepMinSpeed && Time.time >= nextStep)
            {
                AudioManager.Play(SfxId.Footstep);
                nextStep = Time.time + footstepInterval;
            }

            wasGrounded = grounded;
            wasDashing = movement.IsDashing;
        }
    }
}
