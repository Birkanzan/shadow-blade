using System;
using ShadowBlade.Player;
using UnityEngine;

namespace ShadowBlade.Levels
{
    /// <summary>Bölüm sonundaki torii kapısı. Oyuncu içinden geçince bölüm biter.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class LevelGoal : MonoBehaviour
    {
        public event Action Reached;

        private float nextAllowed;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryReach(other);

        private void OnTriggerStay2D(Collider2D other) => TryReach(other);

        private void TryReach(Collider2D other)
        {
            // Düşman kalmışsa LevelBuilder uyarı verir; oyuncu kapıya tekrar girince yeniden denenir.
            if (Time.time < nextAllowed || other.GetComponentInParent<PlayerMovement>() == null)
                return;
            nextAllowed = Time.time + 2f;
            Reached?.Invoke();
        }
    }
}
