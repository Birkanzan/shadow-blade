using System;
using UnityEngine;

namespace ShadowBlade.Combat
{
    /// <summary>Hasar alan her şey için ortak can bileşeni.</summary>
    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHealth = 3;
        [Tooltip("Hasar aldıktan sonra yeni hasarın yok sayıldığı süre (saniye).")]
        [SerializeField, Min(0f)] private float invulnerabilityTime = 0.8f;

        private float invulnerableUntil;

        public int Current { get; private set; }
        public int Max => maxHealth;
        public bool IsDead => Current <= 0;
        public bool IsInvulnerable => Time.time < invulnerableUntil;

        /// <summary>Can değeri her değiştiğinde (hasar, iyileşme, sıfırlama).</summary>
        public event Action<Health> Changed;
        /// <summary>Hasar alındığında; parametre hasar kaynağının dünya konumu.</summary>
        public event Action<Vector2> Damaged;
        public event Action Died;

        private void Awake()
        {
            Current = maxHealth;
        }

        /// <summary>Hasar uygular. Ölü veya dokunulmazsa false döner.</summary>
        /// <param name="ignoreInvulnerability">Düşme gibi kaçınılmaz hasarlar için true.</param>
        public bool TakeDamage(int amount, Vector2 source, bool ignoreInvulnerability = false)
        {
            if (amount <= 0 || IsDead || (!ignoreInvulnerability && IsInvulnerable))
                return false;

            Current = Mathf.Max(0, Current - amount);
            invulnerableUntil = Time.time + invulnerabilityTime;
            Changed?.Invoke(this);
            Damaged?.Invoke(source);
            if (Current == 0)
                Died?.Invoke();
            return true;
        }

        /// <summary>Azami canı değiştirir (zorluk ayarı, boss klonları için).</summary>
        public void SetMaxHealth(int max, bool refill = true)
        {
            maxHealth = Mathf.Max(1, max);
            Current = refill ? maxHealth : Mathf.Min(Current, maxHealth);
            Changed?.Invoke(this);
        }

        public void ResetHealth()
        {
            Current = maxHealth;
            Changed?.Invoke(this);
        }

        public void SetInvulnerable(float seconds)
        {
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
        }
    }
}
