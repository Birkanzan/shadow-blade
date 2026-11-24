using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowBlade.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference jumpAction;
        [SerializeField] private InputActionReference dashAction;
        [SerializeField] private InputActionReference attackAction;
        [SerializeField] private InputActionReference throwAction;
        [SerializeField] private InputActionReference teleportAction;

        private InputAction runtimeMove;
        private InputAction runtimeJump;
        private InputAction runtimeDash;
        private InputAction runtimeAttack;
        private InputAction runtimeThrow;
        private InputAction runtimeTeleport;
        private bool teleportPending;
        private bool attackPending;
        private bool throwPending;
        private bool dashPending;
        private bool jumpPending;
        private double jumpPressedAt;

        public float Horizontal => isActiveAndEnabled && runtimeMove != null
            ? Mathf.Clamp(runtimeMove.ReadValue<Vector2>().x, -1f, 1f)
            : 0f;

        public float Vertical => isActiveAndEnabled && runtimeMove != null
            ? Mathf.Clamp(runtimeMove.ReadValue<Vector2>().y, -1f, 1f)
            : 0f;

        private void Awake()
        {
            if (moveAction == null || moveAction.action == null ||
                jumpAction == null || jumpAction.action == null)
            {
                Debug.LogError("PlayerInputReader: Move ve Jump eylemlerini Inspector üzerinden atayın.", this);
                enabled = false;
                return;
            }

            // Kopyalar, paylaşılan giriş dosyasının etkinlik durumunu değiştirmez.
            runtimeMove = moveAction.action.Clone();
            runtimeJump = jumpAction.action.Clone();
            runtimeJump.performed += OnJumpPerformed;

            if (dashAction != null && dashAction.action != null)
            {
                runtimeDash = dashAction.action.Clone();
                runtimeDash.performed += OnDashPerformed;
            }
            else
            {
                Debug.LogWarning("PlayerInputReader: Dash eylemi atanmadı; hareket ve zıplama çalışır, dash kullanılamaz.", this);
            }

            if (attackAction != null && attackAction.action != null)
            {
                runtimeAttack = attackAction.action.Clone();
                runtimeAttack.performed += OnAttackPerformed;
            }
            if (throwAction != null && throwAction.action != null)
            {
                runtimeThrow = throwAction.action.Clone();
                runtimeThrow.performed += OnThrowPerformed;
            }
            if (teleportAction != null && teleportAction.action != null)
            {
                runtimeTeleport = teleportAction.action.Clone();
                runtimeTeleport.performed += OnTeleportPerformed;
            }
        }

        private void OnEnable()
        {
            runtimeMove?.Enable();
            runtimeJump?.Enable();
            runtimeDash?.Enable();
            runtimeAttack?.Enable();
            runtimeThrow?.Enable();
            runtimeTeleport?.Enable();
        }

        private void OnDisable()
        {
            runtimeMove?.Disable();
            runtimeJump?.Disable();
            runtimeDash?.Disable();
            runtimeAttack?.Disable();
            runtimeThrow?.Disable();
            runtimeTeleport?.Disable();
            teleportPending = false;
            jumpPending = false;
            dashPending = false;
            attackPending = false;
            throwPending = false;
        }

        private void OnDestroy()
        {
            if (runtimeJump != null)
                runtimeJump.performed -= OnJumpPerformed;
            if (runtimeDash != null)
                runtimeDash.performed -= OnDashPerformed;
            if (runtimeAttack != null)
                runtimeAttack.performed -= OnAttackPerformed;
            if (runtimeThrow != null)
                runtimeThrow.performed -= OnThrowPerformed;
            if (runtimeTeleport != null)
                runtimeTeleport.performed -= OnTeleportPerformed;
            runtimeMove?.Dispose();
            runtimeJump?.Dispose();
            runtimeDash?.Dispose();
            runtimeAttack?.Dispose();
            runtimeThrow?.Dispose();
            runtimeTeleport?.Dispose();
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            jumpPending = true;
            jumpPressedAt = Time.timeAsDouble;
        }

        public bool ConsumeJumpPress(out double pressedAt)
        {
            pressedAt = jumpPressedAt;
            bool result = jumpPending;
            jumpPending = false;
            return result;
        }

        private void OnDashPerformed(InputAction.CallbackContext context)
        {
            dashPending = true;
        }

        public bool ConsumeDashPress()
        {
            bool result = dashPending;
            dashPending = false;
            return result;
        }

        private void OnAttackPerformed(InputAction.CallbackContext context) => attackPending = true;
        private void OnThrowPerformed(InputAction.CallbackContext context) => throwPending = true;

        /// <summary>Son karedeki kılıç basışını tüketir.</summary>
        public bool ConsumeAttackPress()
        {
            bool result = attackPending;
            attackPending = false;
            return result;
        }

        private void OnTeleportPerformed(InputAction.CallbackContext context) => teleportPending = true;

        /// <summary>Son karedeki sis bombası (ışınlanma) basışını tüketir.</summary>
        public bool ConsumeTeleportPress()
        {
            bool result = teleportPending;
            teleportPending = false;
            return result;
        }

        /// <summary>Son karedeki kunai basışını tüketir.</summary>
        public bool ConsumeThrowPress()
        {
            bool result = throwPending;
            throwPending = false;
            return result;
        }
    }
}
