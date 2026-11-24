using System;
using System.Collections;
using ShadowBlade.Audio;
using ShadowBlade.Combat;
using ShadowBlade.Player;
using ShadowBlade.Core;
using UnityEngine;

namespace ShadowBlade.Enemies.Bosses
{
    /// <summary>Bir süre ayarı: 1. aşama ve 2. aşama (can yarının altındayken) değerleri.</summary>
    [Serializable]
    public struct PhaseTime
    {
        public float phase1;
        public float phase2;

        public PhaseTime(float phase1, float phase2)
        {
            this.phase1 = phase1;
            this.phase2 = phase2;
        }

        public float Get(bool phase2Active) => phase2Active ? phase2 : phase1;
    }

    /// <summary>
    /// Boss'ların ortak altyapısı: oyuncu arenaya girince uyanır, temas hasarı verir,
    /// hasar alınca parlar, canı yarıya inince ikinci aşamaya geçer, ölünce
    /// <see cref="Defeated"/> olayını yayınlar. Saldırı düzenini alt sınıf yazar.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public abstract class BossBase : MonoBehaviour
    {
        protected static readonly int IdleAnim = Animator.StringToHash("Idle");
        protected static readonly int RunAnim = Animator.StringToHash("Run");
        protected static readonly int JumpAnim = Animator.StringToHash("Jump");
        protected static readonly int FallAnim = Animator.StringToHash("Fall");
        protected static readonly int AttackAnim = Animator.StringToHash("Attack");
        protected static readonly int ThrowAnim = Animator.StringToHash("Throw");
        protected static readonly int DeadAnim = Animator.StringToHash("Dead");

        [Header("Kimlik")]
        [SerializeField] private string displayName = "Boss";

        [Header("Bileşenler")]
        [SerializeField] protected Rigidbody2D body;
        [SerializeField] protected Health health;
        [SerializeField] protected Collider2D bodyCollider;
        [SerializeField] protected SpriteRenderer sprite;
        [SerializeField] protected Animator animator;
        [SerializeField] protected SpriteRenderer eyes;
        [SerializeField] protected LayerMask groundMask;
        [SerializeField] protected LayerMask playerMask;

        [Header("Genel")]
        [SerializeField, Min(0)] private int contactDamage = 1;
        [SerializeField] private Color hurtFlash = new Color(1f, 0.6f, 0.6f, 1f);
        [SerializeField] protected GameObject smokePrefab;
        [Tooltip("Savaş başladıktan sonra ilk saldırıya kadar bekleme (saniye).")]
        [SerializeField, Min(0f)] private float startDelay = 0.8f;

        public string DisplayName => displayName;
        public Health Health => health;
        public bool IsActive { get; private set; }

        /// <summary>Savaş başladığında (can çubuğunu göstermek için).</summary>
        public event Action Activated;
        public event Action Defeated;

        protected Transform player;
        protected PlayerMovement playerMovement;
        protected float facing = -1f;
        protected float arenaMin = -1000f;
        protected float arenaMax = 1000f;
        protected float floorY;
        protected Color baseColor;
        protected bool dead;

        private Vector2 home;
        private Vector3 eyesLocal;
        private int currentAnim;
        private bool phase2Announced;

        protected bool Phase2 => health.Current <= health.Max / 2;
        protected float DistanceToPlayer => player != null ? Mathf.Abs(player.position.x - transform.position.x) : 999f;

        /// <summary>LevelBuilder arenayı bildirir: zeminin sol/sağ sınırı ve üst yüzeyi.</summary>
        public void SetArena(float min, float max, float floor)
        {
            arenaMin = min;
            arenaMax = max;
            floorY = floor;
        }

        protected virtual void Awake()
        {
            home = transform.position;
            baseColor = sprite.color;
            if (eyes != null)
                eyesLocal = eyes.transform.localPosition;
            for (int layer = 0; layer < 32; layer++)
                if ((playerMask.value & (1 << layer)) != 0)
                    Physics2D.IgnoreLayerCollision(gameObject.layer, layer, true);
        }

        protected virtual void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        protected virtual void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        /// <summary>Hedef oyuncuyu doğrudan verir (LevelBuilder); verilmezse Start'ta aranır.</summary>
        public void SetTarget(PlayerMovement target)
        {
            playerMovement = target;
            player = target != null ? target.transform : null;
        }

        private void Start()
        {
            if (playerMovement == null)
                playerMovement = FindAnyObjectByType<PlayerMovement>();
            if (playerMovement != null)
                player = playerMovement.transform;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            PlayAnim(IdleAnim, true);
            // Savaş sahne açılır açılmaz başlar; boss oyuncuyu mesafeden bağımsız algılar.
            while (player == null)
                yield return null;
            if (!IsActive)
            {
                IsActive = true;
                Activated?.Invoke();
            }
            FacePlayer();
            yield return new WaitForSeconds(startDelay);
            yield return Fight();
        }

        /// <summary>Saldırı döngüsü; normalde hiç bitmez.</summary>
        protected abstract IEnumerator Fight();

        /// <summary>Oyuncu ölünce: boss canı dolar, başlangıca döner, oyuncu yaklaşınca yeniden başlar.</summary>
        public virtual void ResetFight()
        {
            if (dead)
                return;
            StopAllCoroutines();
            OnResetFight();
            health.ResetHealth();
            body.linearVelocity = Vector2.zero;
            body.position = home;
            transform.position = home;
            sprite.enabled = true;
            sprite.color = baseColor;
            phase2Announced = false;
            StartCoroutine(Run());
        }

        protected virtual void OnResetFight() { }

        protected virtual void FixedUpdate()
        {
            if (dead || !IsActive || contactDamage <= 0 || !sprite.enabled)
                return;
            Bounds b = bodyCollider.bounds;
            Collider2D hit = Physics2D.OverlapBox(b.center, b.size * 0.8f, 0f, playerMask);
            Health target = hit != null ? hit.GetComponentInParent<Health>() : null;
            if (target != null)
                target.TakeDamage(contactDamage, transform.position);
        }

        // ---------- Yardımcılar ----------
        protected void FacePlayer()
        {
            if (player != null && Mathf.Abs(player.position.x - transform.position.x) > 0.1f)
                SetFacing(Mathf.Sign(player.position.x - transform.position.x));
        }

        protected void SetFacing(float dir)
        {
            facing = dir < 0f ? -1f : 1f;
            sprite.flipX = facing < 0f;
            if (eyes != null)
                eyes.transform.localPosition = new Vector3(eyesLocal.x * facing, eyesLocal.y, eyesLocal.z);
        }

        protected void PlayAnim(int hash, bool restart = false)
        {
            if (!restart && hash == currentAnim)
                return;
            currentAnim = hash;
            animator.Play(hash, 0, 0f);
        }

        protected void StopX()
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        }

        protected bool IsGrounded()
        {
            Bounds b = bodyCollider.bounds;
            return Physics2D.BoxCast(b.center, new Vector2(b.size.x * 0.8f, 0.1f), 0f, Vector2.down,
                b.extents.y + 0.05f, groundMask);
        }

        /// <summary>Kutu içindeki oyuncuya hasar verir; vurduysa true.</summary>
        protected bool Strike(Vector2 offset, Vector2 size, int damage)
        {
            Vector2 center = (Vector2)transform.position + new Vector2(offset.x * facing, offset.y);
            Collider2D hit = Physics2D.OverlapBox(center, size, 0f, playerMask);
            Health target = hit != null ? hit.GetComponentInParent<Health>() : null;
            return target != null && target.TakeDamage(damage, transform.position);
        }

        /// <summary>Saldırı öncesi uyarı: göz ve gövde kısa süre kızarır.</summary>
        protected IEnumerator Telegraph(float duration)
        {
            float end = Time.time + duration;
            while (Time.time < end && !dead)
            {
                bool on = Mathf.FloorToInt((end - Time.time) * 14f) % 2 == 0;
                sprite.color = on ? new Color(0.75f, 0.1f, 0.15f, baseColor.a) : baseColor;
                yield return null;
            }
            sprite.color = baseColor;
        }

        protected void SpawnSmoke(Vector2 at)
        {
            if (smokePrefab != null)
                Pool.Spawn(smokePrefab, at, Quaternion.identity);
        }

        protected float ClampToArena(float x, float margin = 1.2f) =>
            Mathf.Clamp(x, arenaMin + margin, arenaMax - margin);

        // ---------- Hasar ve ölüm ----------
        private void OnDamaged(Vector2 source)
        {
            if (dead)
                return;
            StartCoroutine(FlashRoutine());
            if (!phase2Announced && Phase2)
            {
                phase2Announced = true;
                OnPhase2();
            }
        }

        /// <summary>Can yarıya inince bir kez çağrılır.</summary>
        protected virtual void OnPhase2()
        {
            if (eyes != null)
                eyes.transform.localScale *= 1.3f;
        }

        private IEnumerator FlashRoutine()
        {
            sprite.color = hurtFlash;
            yield return new WaitForSeconds(0.07f);
            if (!dead)
                sprite.color = baseColor;
        }

        private void OnDied()
        {
            dead = true;
            StopAllCoroutines();
            OnResetFight();
            AudioManager.Play(SfxId.EnemyDeath);
            body.linearVelocity = Vector2.zero;
            body.bodyType = RigidbodyType2D.Kinematic;
            bodyCollider.enabled = false;
            sprite.enabled = true;
            sprite.color = baseColor;
            if (eyes != null)
                eyes.enabled = false;
            animator.speed = 0.7f;
            PlayAnim(DeadAnim, true);
            SpawnSmoke(transform.position);
            Defeated?.Invoke();
            StartCoroutine(FadeOut());
        }

        private IEnumerator FadeOut()
        {
            yield return new WaitForSeconds(1.6f);
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                Color c = baseColor;
                c.a = 1f - t;
                sprite.color = c;
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
