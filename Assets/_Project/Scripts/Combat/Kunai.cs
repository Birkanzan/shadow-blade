using ShadowBlade.Audio;
using ShadowBlade.Core;
using UnityEngine;

namespace ShadowBlade.Combat
{
    /// <summary>
    /// Düz giden fırlatma bıçağı. Fizik bileşeni kullanmaz; her karede ışın atarak
    /// duvara ya da düşmana çarpıp çarpmadığını kontrol eder.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Kunai : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float speed = 22f;
        [SerializeField, Min(0.1f)] private float lifetime = 1.2f;
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField] private SpriteRenderer sprite;

        private Vector2 direction = Vector2.right;
        private LayerMask hitMask;
        private float dieAt;
        private bool stuck;

        private void OnEnable() => stuck = false;

        public void Launch(Vector2 dir, LayerMask mask)
        {
            direction = dir.normalized;
            hitMask = mask;
            dieAt = Time.time + lifetime;
            // Görsel sağa bakıyor; uçuş yönüne döndür (yağmur gibi aşağı da atılabilir).
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            if (sprite != null)
                sprite.flipY = direction.x < 0f; // sola giderken baş aşağı görünmesin
        }

        private void Update()
        {
            if (Time.time >= dieAt)
            {
                Pool.Release(gameObject);
                return;
            }
            if (stuck)
                return;

            float step = speed * Time.deltaTime;
            RaycastHit2D hit = Physics2D.Raycast(transform.position, direction, step, hitMask);
            if (hit.collider == null)
            {
                transform.position += (Vector3)(direction * step);
                return;
            }

            transform.position = hit.point;
            var health = hit.collider.GetComponentInParent<Health>();
            if (health != null)
            {
                if (health.TakeDamage(damage, (Vector2)transform.position - direction))
                    AudioManager.Play(SfxId.SwordHit, 0.8f);
                Pool.Release(gameObject);
            }
            else
            {
                // Duvara saplanıp kısa süre sonra kaybolsun.
                AudioManager.Play(SfxId.KunaiHitWall);
                stuck = true;
                dieAt = Time.time + 0.6f;
            }
        }
    }
}
