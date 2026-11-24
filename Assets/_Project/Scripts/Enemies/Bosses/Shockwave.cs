using ShadowBlade.Combat;
using ShadowBlade.Core;
using UnityEngine;

namespace ShadowBlade.Enemies.Bosses
{
    /// <summary>
    /// Yer boyunca ilerleyen şok dalgası. Oyuncu üzerinden zıplayarak kaçar.
    /// Duvara çarpınca ya da ömrü dolunca kaybolur.
    /// </summary>
    public sealed class Shockwave : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float speed = 9f;
        [SerializeField, Min(0.1f)] private float lifetime = 3f;
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField] private Vector2 hitSize = new Vector2(0.7f, 1.1f);
        [SerializeField] private SpriteRenderer visual;

        private float dir = 1f;
        private float dieAt;
        private LayerMask playerMask;
        private LayerMask wallMask;
        private bool hitPlayer;
        private float baseSpeed = -1f;

        public void Launch(float direction, LayerMask player, LayerMask walls, float speedMultiplier = 1f)
        {
            dir = direction < 0f ? -1f : 1f;
            playerMask = player;
            wallMask = walls;
            if (baseSpeed < 0f)
                baseSpeed = speed;
            speed = baseSpeed * speedMultiplier; // havuzda tekrar kullanılınca birikmesin
            hitPlayer = false;
            dieAt = Time.time + lifetime;
            if (visual != null)
                visual.flipX = dir < 0f;
        }

        private void Update()
        {
            if (Time.time >= dieAt)
            {
                Pool.Release(gameObject);
                return;
            }

            float step = speed * Time.deltaTime;
            // Duvar: dalganın gövde yüksekliğinde engel varsa dur.
            if (Physics2D.Raycast((Vector2)transform.position + Vector2.up * 0.5f, Vector2.right * dir, step + 0.3f, wallMask))
            {
                Pool.Release(gameObject);
                return;
            }
            transform.position += Vector3.right * (dir * step);

            if (!hitPlayer)
            {
                Collider2D hit = Physics2D.OverlapBox((Vector2)transform.position + Vector2.up * (hitSize.y * 0.5f), hitSize, 0f, playerMask);
                Health target = hit != null ? hit.GetComponentInParent<Health>() : null;
                if (target != null && target.TakeDamage(damage, transform.position - Vector3.right * dir))
                    hitPlayer = true;
            }

            if (visual != null)
            {
                // Hafif titreşim: dalga canlı görünsün.
                float s = 1f + Mathf.Sin(Time.time * 40f) * 0.08f;
                visual.transform.localScale = new Vector3(visual.transform.localScale.x, Mathf.Abs(s), 1f);
            }
        }
    }
}
