using System.Collections;
using ShadowBlade.Audio;
using ShadowBlade.Combat;
using ShadowBlade.Core;
using UnityEngine;

namespace ShadowBlade.Enemies
{
    /// <summary>
    /// Gölge düşmanları için ortak yapay zekâ. Aynı bileşen üç türü karşılar:
    /// <list type="bullet">
    /// <item>Kılıçlı ninja: devriye, kovalama, yakın saldırı.</item>
    /// <item>Kunai atıcı (<see cref="ranged"/>): mesafe korur, oyuncu yaklaşınca geri çekilir, kunai fırlatır.</item>
    /// <item>Ağır samuray (<see cref="knockbackImmune"/>): yavaş, çok canlı, geri tepmez, geniş vuruş.</item>
    /// </list>
    /// Platform kenarından düşmez.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public sealed class EnemyNinja : MonoBehaviour
    {
        private enum State { Patrol, Chase, Attack, Hurt, Dead }

        private static readonly int IdleAnim = Animator.StringToHash("Idle");
        private static readonly int RunAnim = Animator.StringToHash("Run");
        private static readonly int DeadAnim = Animator.StringToHash("Dead");

        [Header("Bileşenler")]
        [Tooltip("Bu Y değerinin altına düşen düşman ölür.")]
        [SerializeField] private float killY = -12f;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private Health health;
        [SerializeField] private Collider2D bodyCollider;
        [SerializeField] private SpriteRenderer sprite;
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer eyes;
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private LayerMask playerMask;

        [Header("Hareket")]
        [SerializeField, Min(0f)] private float patrolSpeed = 2f;
        [SerializeField, Min(0f)] private float chaseSpeed = 4.5f;
        [SerializeField, Min(0f)] private float patrolDistance = 3f;
        [SerializeField, Min(0f)] private float patrolPause = 0.8f;

        [Header("Algılama")]
        [SerializeField, Min(0f)] private float detectRange = 7f;
        [SerializeField, Min(0f)] private float loseRange = 10f;
        [SerializeField, Min(0f)] private float verticalTolerance = 2.5f;

        [Header("Saldırı")]
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0f)] private float attackRange = 1.3f;
        [SerializeField, Min(0f)] private float windup = 0.3f;
        [SerializeField, Min(0f)] private float recovery = 0.45f;
        [SerializeField, Min(0f)] private float attackCooldown = 0.9f;
        [SerializeField] private Vector2 attackOffset = new Vector2(0.85f, 0.1f);
        [SerializeField] private Vector2 attackSize = new Vector2(1.4f, 1.3f);
        [Tooltip("Saldırıda oynatılacak animasyon durumu (Attack veya Throw).")]
        [SerializeField] private string attackAnimation = "Attack";

        [Header("Uzaktan saldırı (kunai atıcı)")]
        [SerializeField] private bool ranged;
        [SerializeField] private Kunai projectilePrefab;
        [Tooltip("Bu mesafeden uzaksa yaklaşır.")]
        [SerializeField, Min(0f)] private float preferredRange = 6.5f;
        [Tooltip("Oyuncu bundan yakınsa geri çekilir.")]
        [SerializeField, Min(0f)] private float retreatRange = 3f;
        [SerializeField] private Vector2 throwOffset = new Vector2(0.5f, 0.25f);

        [Header("Hasar tepkisi")]
        [SerializeField] private bool knockbackImmune;
        [SerializeField] private Vector2 knockback = new Vector2(5f, 3f);
        [SerializeField, Min(0f)] private float hurtStun = 0.3f;
        [SerializeField] private Color hurtFlash = new Color(1f, 0.55f, 0.55f, 1f);
        [SerializeField] private GameObject deathEffectPrefab;

        [Header("Görsel")]
        [Tooltip("Animasyon hızı; ağır düşmanlar için 1'den küçük.")]
        [SerializeField, Min(0.1f)] private float animationSpeed = 1f;

        private State state;
        private Transform player;
        private Vector2 home;
        private float facing = 1f;
        private float stateUntil;
        private float nextAttackTime;
        private bool attackHitDone;
        private Color baseColor;
        private Vector3 eyesLocal;
        private int currentAnim;
        private int attackAnimHash;

        private void Reset()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
            bodyCollider = GetComponent<Collider2D>();
            sprite = GetComponentInChildren<SpriteRenderer>();
            animator = GetComponentInChildren<Animator>();
        }

        private void Awake()
        {
            home = transform.position;
            baseColor = sprite.color;
            attackAnimHash = Animator.StringToHash(attackAnimation);
            animator.speed = animationSpeed;
            // Düşman ve oyuncu birbirini itmesin; hasar yalnızca saldırılarla verilir.
            for (int layer = 0; layer < 32; layer++)
                if ((playerMask.value & (1 << layer)) != 0)
                    Physics2D.IgnoreLayerCollision(gameObject.layer, layer, true);
            if (eyes != null)
                eyesLocal = eyes.transform.localPosition;
        }

        /// <summary>Hedef oyuncuyu doğrudan verir (LevelBuilder / boss); verilmezse Start'ta aranır.</summary>
        public void SetTarget(Transform target) => player = target;

        private void Start()
        {
            if (player != null)
                return;
            var playerHealth = FindPlayer();
            if (playerHealth != null)
                player = playerHealth.transform;
        }

        /// <summary>
        /// Bölüm zorluğunu uygular: hız çarpanı ve saldırı sıklığı (küçük = daha sık).
        /// </summary>
        public void ApplyDifficulty(float speedMultiplier, float cooldownMultiplier)
        {
            patrolSpeed *= speedMultiplier;
            chaseSpeed *= speedMultiplier;
            attackCooldown *= cooldownMultiplier;
            windup *= Mathf.Lerp(1f, cooldownMultiplier, 0.5f);
        }

        public void SetPatrolDistance(float distance)
        {
            if (distance > 0f)
                patrolDistance = distance;
        }

        /// <summary>Boss klonları gibi, oyuncuyu baştan tanıyarak doğan düşmanlar için.</summary>
        public void StartChasing()
        {
            if (player == null)
            {
                var h = FindPlayer();
                if (h != null)
                    player = h.transform;
            }
            state = State.Chase;
        }

        private Health FindPlayer()
        {
            foreach (var h in FindObjectsByType<Health>())
                if (((1 << h.gameObject.layer) & playerMask.value) != 0)
                    return h;
            return null;
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        private void FixedUpdate()
        {
            if (state == State.Dead)
                return;

            // Çukura düşen düşman ölür; yoksa "tüm düşmanları yen" şartı bölümü kilitler.
            if (transform.position.y < killY)
            {
                health.TakeDamage(health.Current, transform.position, true);
                return;
            }

            Vector2 v = body.linearVelocity;
            switch (state)
            {
                case State.Patrol: v.x = Patrol(); break;
                case State.Chase: v.x = ranged ? RangedChase() : Chase(); break;
                case State.Attack: v.x = 0f; Attack(); break;
                case State.Hurt:
                    if (Time.time >= stateUntil)
                        state = State.Chase;
                    body.linearVelocity = new Vector2(Mathf.MoveTowards(v.x, 0f, 20f * Time.fixedDeltaTime), v.y);
                    UpdateVisuals(0f);
                    return;
            }
            body.linearVelocity = v;
            UpdateVisuals(v.x);
        }

        // ---------- Durumlar ----------
        private float Patrol()
        {
            if (CanSeePlayer(detectRange))
            {
                state = State.Chase;
                return 0f;
            }
            if (Time.time < stateUntil)
                return 0f; // Dönüşte kısa bekleme.

            float offset = transform.position.x - home.x;
            bool tooFar = (facing > 0f && offset > patrolDistance) || (facing < 0f && offset < -patrolDistance);
            if (tooFar || !PathClear(facing))
            {
                facing = -facing;
                stateUntil = Time.time + patrolPause;
                return 0f;
            }
            return facing * patrolSpeed;
        }

        private float Chase()
        {
            if (!KeepChasing())
                return 0f;

            float dx = player.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.1f)
                facing = Mathf.Sign(dx);

            if (Mathf.Abs(dx) <= attackRange && Time.time >= nextAttackTime)
            {
                BeginAttack();
                return 0f;
            }

            if (Mathf.Abs(dx) <= attackRange * 0.8f || !PathClear(facing))
                return 0f; // Kenarda veya çok yakında bekle.
            return facing * chaseSpeed;
        }

        private float RangedChase()
        {
            if (!KeepChasing())
                return 0f;

            float dx = player.position.x - transform.position.x;
            float dist = Mathf.Abs(dx);
            facing = Mathf.Sign(dx == 0f ? facing : dx);

            if (dist < retreatRange)
            {
                // Oyuncudan uzaklaş; arkada zemin yoksa yerinde kal ve at.
                float away = -facing;
                if (PathClear(away))
                    return away * chaseSpeed;
            }
            else if (dist > preferredRange && PathClear(facing))
            {
                return facing * chaseSpeed;
            }

            if (Time.time >= nextAttackTime && dist <= preferredRange + 1.5f)
                BeginAttack();
            return 0f;
        }

        private bool KeepChasing()
        {
            if (player != null && CanSeePlayer(loseRange))
                return true;
            state = State.Patrol;
            home = transform.position;
            return false;
        }

        private void BeginAttack()
        {
            state = State.Attack;
            stateUntil = Time.time + windup + recovery;
            attackHitDone = false;
            PlayAnim(attackAnimHash, true);
        }

        private void Attack()
        {
            float elapsed = windup + recovery - (stateUntil - Time.time);
            if (!attackHitDone && elapsed >= windup)
            {
                attackHitDone = true;
                if (ranged)
                    ThrowKunai();
                else
                    SwordStrike();
            }
            if (Time.time >= stateUntil)
            {
                nextAttackTime = Time.time + attackCooldown;
                state = State.Chase;
            }
        }

        private void SwordStrike()
        {
            AudioManager.Play(SfxId.EnemyAttack);
            Vector2 center = (Vector2)transform.position + new Vector2(attackOffset.x * facing, attackOffset.y);
            Collider2D hit = Physics2D.OverlapBox(center, attackSize, 0f, playerMask);
            Health target = hit != null ? hit.GetComponentInParent<Health>() : null;
            if (target != null)
                target.TakeDamage(damage, transform.position);
        }

        private void ThrowKunai()
        {
            if (projectilePrefab == null || player == null)
                return;
            AudioManager.Play(SfxId.KunaiThrow, 0.8f);
            Vector2 from = (Vector2)transform.position + new Vector2(throwOffset.x * facing, throwOffset.y);
            Vector2 to = (Vector2)player.position + Vector2.up * 0.1f;
            Vector2 dir = to - from;
            // Yatay atış; dikey sapmayı sınırla ki duvardan sekiyormuş gibi görünmesin.
            dir.y = Mathf.Clamp(dir.y, -Mathf.Abs(dir.x) * 0.35f, Mathf.Abs(dir.x) * 0.35f);
            Kunai k = Pool.Spawn(projectilePrefab, from, Quaternion.identity);
            k.Launch(dir, playerMask | groundMask);
        }

        // ---------- Algılama ----------
        private bool CanSeePlayer(float range)
        {
            if (player == null || !player.gameObject.activeInHierarchy)
                return false;
            Vector2 d = player.position - transform.position;
            if (Mathf.Abs(d.x) > range || Mathf.Abs(d.y) > verticalTolerance)
                return false;
            // Arada duvar varsa göremez.
            return !Physics2D.Linecast(transform.position, player.position, groundMask);
        }

        /// <summary>Verilen yönde zemin var ve duvar yok mu?</summary>
        private bool PathClear(float dir)
        {
            Bounds b = bodyCollider.bounds;
            Vector2 front = new Vector2(dir > 0f ? b.max.x + 0.1f : b.min.x - 0.1f, b.min.y + 0.1f);
            bool groundAhead = Physics2D.Raycast(front, Vector2.down, 0.6f, groundMask);
            bool wallAhead = Physics2D.Raycast(new Vector2(b.center.x, b.min.y + 0.3f), Vector2.right * dir,
                b.extents.x + 0.15f, groundMask);
            return groundAhead && !wallAhead;
        }

        // ---------- Hasar ----------
        private void OnDamaged(Vector2 source)
        {
            if (health.IsDead)
                return;
            StartCoroutine(Flash());
            float dir = transform.position.x >= source.x ? 1f : -1f;
            facing = -dir; // Vurana dön.
            if (knockbackImmune)
            {
                // Ağır düşman: saldırısı yarıda kesilmez, sadece fark edip döner.
                if (state == State.Patrol)
                    state = State.Chase;
                return;
            }
            state = State.Hurt;
            stateUntil = Time.time + hurtStun;
            nextAttackTime = Mathf.Max(nextAttackTime, Time.time + hurtStun + 0.2f);
            body.linearVelocity = new Vector2(knockback.x * dir, knockback.y);
        }

        private IEnumerator Flash()
        {
            sprite.color = hurtFlash;
            yield return new WaitForSeconds(0.08f);
            if (state != State.Dead)
                sprite.color = baseColor;
        }

        private void OnDied()
        {
            state = State.Dead;
            AudioManager.Play(SfxId.EnemyDeath);
            body.linearVelocity = Vector2.zero;
            body.bodyType = RigidbodyType2D.Kinematic;
            bodyCollider.enabled = false;
            if (eyes != null)
                eyes.enabled = false;
            animator.speed = 1f;
            PlayAnim(DeadAnim, true);
            if (deathEffectPrefab != null)
                Pool.Spawn(deathEffectPrefab, transform.position, Quaternion.identity);
            StartCoroutine(FadeAndDestroy());
        }

        private IEnumerator FadeAndDestroy()
        {
            sprite.color = baseColor;
            yield return new WaitForSeconds(0.9f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                Color c = baseColor;
                c.a = 1f - t / 0.6f;
                sprite.color = c;
                yield return null;
            }
            Destroy(gameObject);
        }

        // ---------- Görsel ----------
        private void UpdateVisuals(float vx)
        {
            sprite.flipX = facing < 0f;
            if (eyes != null)
                eyes.transform.localPosition = new Vector3(eyesLocal.x * facing, eyesLocal.y, eyesLocal.z);
            if (state == State.Attack || state == State.Dead)
                return;
            PlayAnim(Mathf.Abs(vx) > 0.1f ? RunAnim : IdleAnim, false);
        }

        private void PlayAnim(int hash, bool restart)
        {
            if (!restart && hash == currentAnim)
                return;
            currentAnim = hash;
            animator.Play(hash, 0, 0f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.5f);
            Gizmos.DrawWireCube(transform.position + new Vector3(attackOffset.x * facing, attackOffset.y), attackSize);
            Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
            Gizmos.DrawWireCube(transform.position, new Vector3(detectRange * 2f, verticalTolerance * 2f));
        }
    }
}
