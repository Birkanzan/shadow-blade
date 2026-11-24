using ShadowBlade.Audio;
using System.Collections.Generic;
using ShadowBlade.Combat;
using ShadowBlade.Core;
using UnityEngine;

namespace ShadowBlade.Player
{
    public enum PlayerAction
    {
        None,
        Attack,
        Throw,
    }

    /// <summary>
    /// Kılıç savuruşu ve kunai fırlatma. Hareketi engellemez; oyuncu koşarken
    /// ve havadayken de saldırabilir. Dash ve geri tepme sırasında saldırı başlamaz.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private LayerMask enemyMask;
        [SerializeField] private LayerMask groundMask;

        [Header("Kılıç")]
        [SerializeField, Min(1)] private int swordDamage = 1;
        [SerializeField, Min(0.05f)] private float attackDuration = 0.33f;
        [Tooltip("Vuruş alanının açık olduğu zaman aralığı (saldırı başlangıcından itibaren, saniye).")]
        [SerializeField] private Vector2 attackActiveWindow = new Vector2(0.06f, 0.2f);
        [SerializeField, Min(0f)] private float attackCooldown = 0.36f;
        [Tooltip("Oyuncu merkezine göre, sağa bakarken.")]
        [SerializeField] private Vector2 attackOffset = new Vector2(0.85f, 0.1f);
        [SerializeField] private Vector2 attackSize = new Vector2(1.5f, 1.4f);

        [Header("Efektler")]
        [Tooltip("Savuruşta oyuncunun önünde beliren parlak kılıç izi.")]
        [SerializeField] private SpriteFlash slashPrefab;
        [Tooltip("Düşmana isabet edince çıkan kıvılcım.")]
        [SerializeField] private SpriteFlash hitSparkPrefab;
        [SerializeField] private Vector2 slashOffset = new Vector2(0.95f, 0.15f);

        [Header("Kunai")]
        [SerializeField] private Kunai kunaiPrefab;
        [SerializeField, Min(0.05f)] private float throwDuration = 0.33f;
        [SerializeField, Min(0f)] private float throwReleaseTime = 0.12f;
        [SerializeField, Min(0f)] private float throwCooldown = 0.45f;
        [SerializeField] private Vector2 throwOffset = new Vector2(0.5f, 0.25f);
        [Tooltip("Art arda atılabilecek kunai sayısı.")]
        [SerializeField, Min(1)] private int maxKunai = 5;
        [Tooltip("Son atıştan sonra bu süre atış yapılmazsa kunailer tamamen dolar (saniye). Her atış süreyi sıfırlar.")]
        [SerializeField, Min(0.1f)] private float kunaiRefillTime = 4.5f;

        private readonly HashSet<Health> hitThisSwing = new HashSet<Health>();
        private readonly List<Collider2D> overlapResults = new List<Collider2D>();
        private float actionStartTime;
        private float nextAttackTime;
        private float nextThrowTime;
        private bool kunaiReleased;
        private bool facingRightAtStart;
        private ChargePool kunaiCharges;

        private ChargePool KunaiCharges => kunaiCharges ??= new ChargePool(maxKunai, kunaiRefillTime);
        public int MaxKunai => KunaiCharges.Max;
        public int KunaiLeft => KunaiCharges.Left(Time.timeAsDouble);
        /// <summary>Dolum ilerlemesi: 0 = yeni atıldı, 1 = dolu.</summary>
        public float KunaiRefillProgress => KunaiCharges.Progress(Time.timeAsDouble);

        /// <summary>Kunai bitmişken atış denendiğinde (arayüz geri bildirimi için).</summary>
        public event System.Action ThrowDenied;

        public PlayerAction CurrentAction { get; private set; }
        /// <summary>Eylem havada mı başladı (animasyon seçimi için).</summary>
        public bool ActionIsAerial { get; private set; }
        /// <summary>Her yeni eylemde artar; aynı animasyonun baştan oynatılması için.</summary>
        public int ActionId { get; private set; }

        private void Reset()
        {
            input = GetComponent<PlayerInputReader>();
            movement = GetComponent<PlayerMovement>();
        }

        private void OnDisable()
        {
            CurrentAction = PlayerAction.None;
            hitThisSwing.Clear();
            if (input != null)
            {
                input.ConsumeAttackPress();
                input.ConsumeThrowPress();
            }
        }

        private void Update()
        {
            bool attackPressed = input.ConsumeAttackPress();
            bool throwPressed = input.ConsumeThrowPress();
            bool canStart = CurrentAction == PlayerAction.None && !movement.IsDashing && !movement.IsKnockedBack;

            if (canStart && attackPressed && Time.time >= nextAttackTime)
                StartAction(PlayerAction.Attack);
            else if (canStart && throwPressed && Time.time >= nextThrowTime && kunaiPrefab != null && KunaiLeft > 0)
                StartAction(PlayerAction.Throw);
            else if (throwPressed && kunaiPrefab != null && KunaiLeft <= 0)
            {
                AudioManager.Play(SfxId.UiClick, 0.6f);
                ThrowDenied?.Invoke();
            }

            UpdateAction();
        }

        private void StartAction(PlayerAction action)
        {
            CurrentAction = action;
            ActionIsAerial = !movement.IsGrounded;
            ActionId++;
            actionStartTime = Time.time;
            facingRightAtStart = movement.IsFacingRight;
            hitThisSwing.Clear();
            kunaiReleased = false;

            if (action == PlayerAction.Attack)
            {
                nextAttackTime = Time.time + attackCooldown;
                SpawnSlash();
            }
            else
            {
                nextThrowTime = Time.time + throwCooldown;
                KunaiCharges.TryUse(Time.timeAsDouble); // her atış dolum süresini sıfırlar
            }
        }

        private void UpdateAction()
        {
            if (CurrentAction == PlayerAction.None)
                return;

            float t = Time.time - actionStartTime;
            // Dash veya geri tepme eylemi keser.
            if (movement.IsDashing || movement.IsKnockedBack)
            {
                CurrentAction = PlayerAction.None;
                return;
            }

            if (CurrentAction == PlayerAction.Attack)
            {
                if (t >= attackActiveWindow.x && t <= attackActiveWindow.y)
                    DoSwordHit();
                if (t >= attackDuration)
                    CurrentAction = PlayerAction.None;
            }
            else if (CurrentAction == PlayerAction.Throw)
            {
                if (!kunaiReleased && t >= throwReleaseTime)
                {
                    kunaiReleased = true;
                    SpawnKunai();
                }
                if (t >= throwDuration)
                    CurrentAction = PlayerAction.None;
            }
        }

        private Vector2 Facing => (facingRightAtStart ? Vector2.right : Vector2.left);

        private void DoSwordHit()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(attackOffset.x * Facing.x, attackOffset.y);
            var filter = new ContactFilter2D();
            filter.SetLayerMask(enemyMask);
            filter.useTriggers = true;
            overlapResults.Clear();
            Physics2D.OverlapBox(center, attackSize, 0f, filter, overlapResults);

            foreach (Collider2D col in overlapResults)
            {
                var health = col.GetComponentInParent<Health>();
                if (health == null || !hitThisSwing.Add(health))
                    continue;
                if (health.TakeDamage(swordDamage, transform.position))
                {
                    AudioManager.Play(SfxId.SwordHit);
                    if (hitSparkPrefab != null)
                        Pool.Spawn(hitSparkPrefab, col.bounds.center, Quaternion.identity);
                }
            }
        }

        private void SpawnSlash()
        {
            if (slashPrefab == null)
                return;
            // Oyuncuyla birlikte hareket etsin diye oyuncunun altına yerleştirilir.
            SpriteFlash slash = Pool.Spawn(slashPrefab, transform.position, Quaternion.identity, transform);
            slash.transform.localPosition = new Vector3(slashOffset.x * Facing.x, slashOffset.y, 0f);
            slash.SetDirection(Facing.x);
        }

        private void SpawnKunai()
        {
            Vector2 pos = (Vector2)transform.position + new Vector2(throwOffset.x * Facing.x, throwOffset.y);
            Kunai kunai = Pool.Spawn(kunaiPrefab, pos, Quaternion.identity);
            kunai.Launch(Facing, enemyMask | groundMask);
        }

        private void OnDrawGizmosSelected()
        {
            bool right = Application.isPlaying ? facingRightAtStart : true;
            Vector2 center = (Vector2)transform.position + new Vector2(attackOffset.x * (right ? 1f : -1f), attackOffset.y);
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
            Gizmos.DrawWireCube(center, attackSize);
        }
    }
}
