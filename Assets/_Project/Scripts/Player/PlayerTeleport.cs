using System.Collections.Generic;
using ShadowBlade.Audio;
using ShadowBlade.Combat;
using ShadowBlade.Core;
using UnityEngine;

namespace ShadowBlade.Player
{
    /// <summary>
    /// Sis bombası: bulunduğu yerde duman patlatır ve baktığı yöne (ya da basılan yöne)
    /// dash'ten daha uzağa anında ışınlanır. Duvarların içinden geçmez; önünde engel
    /// varsa engelin hemen önünde belirir. Kısa bir dokunulmazlık verir.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerTeleport : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private Health health;
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private GameObject smokePrefab;

        [SerializeField, Min(0.5f)] private float distance = 5.5f;
        [SerializeField, Min(0f)] private float cooldown = 4.5f;
        [Tooltip("Duvara bu kadar mesafe kala durur.")]
        [SerializeField, Min(0f)] private float wallPadding = 0.05f;
        [SerializeField, Min(0f)] private float invulnerability = 0.25f;
        [Tooltip("Işınlandıktan sonra bu süre yerçekimi hafifler; havada kısa bir asılı kalma hissi verir.")]
        [SerializeField, Min(0f)] private float hangTime = 0.12f;

        private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
        private float readyTime;
        private float hangUntil;
        private float normalGravity;

        /// <summary>Bekleme süresi dolmadan kullanılmak istendiğinde (arayüz geri bildirimi için).</summary>
        public event System.Action Denied;

        /// <summary>0 = hazır, 1 = yeni kullanıldı (arayüz göstergesi için).</summary>
        public float CooldownRemaining => Mathf.Max(0f, readyTime - Time.time);

        public float CooldownFraction => cooldown <= 0f ? 0f : Mathf.Clamp01((readyTime - Time.time) / cooldown);

        private void Reset()
        {
            input = GetComponent<PlayerInputReader>();
            movement = GetComponent<PlayerMovement>();
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
        }

        private void Awake()
        {
            normalGravity = body.gravityScale;
        }

        private void OnDisable()
        {
            body.gravityScale = normalGravity;
            hangUntil = 0f;
            input.ConsumeTeleportPress();
        }

        private void Update()
        {
            if (hangUntil > 0f && Time.time >= hangUntil)
            {
                body.gravityScale = normalGravity;
                hangUntil = 0f;
            }

            bool pressed = input.ConsumeTeleportPress();
            if (pressed && Time.time < readyTime)
            {
                AudioManager.Play(SfxId.UiClick, 0.6f);
                Denied?.Invoke();
                return;
            }
            if (!pressed || !movement.enabled || movement.IsKnockedBack)
                return;

            float dir = input.Horizontal != 0f ? Mathf.Sign(input.Horizontal) : (movement.IsFacingRight ? 1f : -1f);
            Teleport(dir);
        }

        private void Teleport(float dir)
        {
            Vector2 start = body.position;
            float travel = distance;

            // Gövde şeklini yol boyunca kaydırarak ilk engeli bul.
            var filter = new ContactFilter2D();
            filter.SetLayerMask(groundMask);
            filter.useTriggers = false;
            hits.Clear();
            body.Cast(new Vector2(dir, 0f), filter, hits, distance);
            foreach (RaycastHit2D h in hits)
            {
                // Üstünde durulan zemin ve tavan engel sayılmaz; yalnızca duvarlar.
                if (Mathf.Abs(h.normal.y) > 0.7f || (h.collider != null && h.collider.usedByEffector))
                    continue;
                travel = Mathf.Min(travel, h.distance - wallPadding);
            }
            if (travel < 0.3f)
                return; // dibinde duvar var; boşa harcama

            readyTime = Time.time + cooldown;
            Vector2 end = start + new Vector2(dir * travel, 0f);

            SpawnSmoke(start);
            body.position = end;
            transform.position = end; // interpolasyon eski konumdan "kaymasın"
            body.linearVelocity = new Vector2(0f, Mathf.Max(0f, body.linearVelocity.y));
            if (hangTime > 0f)
            {
                body.gravityScale = normalGravity * 0.25f;
                hangUntil = Time.time + hangTime;
            }
            SpawnSmoke(end);

            if (health != null)
                health.SetInvulnerable(invulnerability);
            AudioManager.Play(SfxId.Teleport);
        }

        private void SpawnSmoke(Vector2 at)
        {
            if (smokePrefab != null)
                Pool.Spawn(smokePrefab, at, Quaternion.identity);
        }
    }
}
