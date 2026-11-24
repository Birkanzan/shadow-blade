using System.Collections;
using ShadowBlade.Combat;
using UnityEngine;

namespace ShadowBlade.Player
{
    /// <summary>
    /// Oyuncunun hasar tepkisi, ölümü ve son checkpoint'ten yeniden doğması.
    /// Düşmek 1 can götürür ve oyuncuyu checkpoint'e geri koyar.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerRespawn : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private SpriteRenderer visual;

        [Header("Hasar tepkisi")]
        [SerializeField] private Vector2 knockbackVelocity = new Vector2(7f, 8f);
        [SerializeField, Min(0f)] private float knockbackDuration = 0.22f;
        [SerializeField, Min(0.01f)] private float flickerInterval = 0.07f;

        [Header("Ölüm ve yeniden doğma")]
        [Tooltip("Bu Y değerinin altına düşen oyuncu kaybolmuş sayılır.")]
        [SerializeField] private float killY = -12f;
        [SerializeField, Min(0f)] private float deathDelay = 1.1f;
        [SerializeField, Min(0f)] private float fallDelay = 0.4f;
        [SerializeField, Min(0f)] private float spawnInvulnerability = 1f;

        private Vector2 checkpoint;
        private bool respawning;

        /// <summary>Oyuncu yeniden doğduğunda; parametre: ölümden mi (true) düşmeden mi (false).</summary>
        public event System.Action<bool> Respawned;

        /// <summary>Ölüm animasyonu oynatılıyor mu.</summary>
        public bool IsDead { get; private set; }

        private void Reset()
        {
            health = GetComponent<Health>();
            movement = GetComponent<PlayerMovement>();
            combat = GetComponent<PlayerCombat>();
            body = GetComponent<Rigidbody2D>();
            visual = GetComponentInChildren<SpriteRenderer>();
        }

        private void Awake()
        {
            checkpoint = transform.position;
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

        public void SetCheckpoint(Vector2 position, bool refillHealth)
        {
            checkpoint = position;
            if (refillHealth && !health.IsDead)
                health.ResetHealth();
        }

        private void Update()
        {
            if (!respawning && transform.position.y < killY)
            {
                // Düşme kaçınılmaz hasardır; dokunulmazlık bunu engellemez.
                bool died = health.TakeDamage(1, transform.position, true) && health.IsDead;
                if (!died)
                    StartCoroutine(RespawnRoutine(fallDelay, false));
            }

            if (!respawning && health.IsInvulnerable)
                visual.enabled = Mathf.FloorToInt(Time.time / flickerInterval) % 2 == 0;
            else if (!respawning)
                visual.enabled = true;
        }

        private void OnDamaged(Vector2 source)
        {
            if (respawning || health.IsDead)
                return;
            float dir = transform.position.x >= source.x ? 1f : -1f;
            movement.ApplyKnockback(new Vector2(knockbackVelocity.x * dir, knockbackVelocity.y), knockbackDuration);
        }

        private void OnDied()
        {
            if (!respawning)
                StartCoroutine(RespawnRoutine(deathDelay, true));
        }

        private IEnumerator RespawnRoutine(float delay, bool playDeath)
        {
            respawning = true;
            IsDead = playDeath;
            SetControl(false);
            visual.enabled = playDeath; // Düşüşte görünmez, ölümde animasyon görünsün.

            yield return new WaitForSeconds(delay);

            transform.position = checkpoint;
            body.linearVelocity = Vector2.zero;
            if (health.IsDead)
                health.ResetHealth();
            health.SetInvulnerable(spawnInvulnerability);

            IsDead = false;
            visual.enabled = true;
            SetControl(true);
            respawning = false;
            Respawned?.Invoke(playDeath);
        }

        private void SetControl(bool on)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = on;
            movement.enabled = on;
            if (combat != null)
                combat.enabled = on;
        }
    }
}
