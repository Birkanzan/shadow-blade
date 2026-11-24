using UnityEngine;

namespace ShadowBlade.Player
{
    /// <summary>
    /// Dash başladığında duman patlaması üretir ve dash süresince iz bırakır.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DashEffect : MonoBehaviour
    {
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private ParticleSystem burst;
        [SerializeField] private TrailRenderer trail;
        [SerializeField, Min(1)] private int burstCount = 14;

        private bool wasDashing;

        private void Reset()
        {
            movement = GetComponentInParent<PlayerMovement>();
            burst = GetComponentInChildren<ParticleSystem>();
            trail = GetComponentInChildren<TrailRenderer>();
        }

        private void OnEnable()
        {
            wasDashing = false;
            if (trail != null)
            {
                trail.emitting = false;
                trail.Clear();
            }
        }

        private void LateUpdate()
        {
            if (movement == null)
                return;

            bool dashing = movement.IsDashing;
            if (dashing && !wasDashing && burst != null)
            {
                // Duman oyuncunun gittiği yönün tersine savrulsun.
                var shape = burst.shape;
                shape.rotation = new Vector3(0f, 0f, movement.IsFacingRight ? 180f : 0f);
                burst.Emit(burstCount);
            }

            if (trail != null)
                trail.emitting = dashing;

            wasDashing = dashing;
        }
    }
}
