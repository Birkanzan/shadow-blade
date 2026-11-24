using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowBlade.Levels
{
    public enum EnemyKind
    {
        Ninja,
        KunaiThrower,
        Samurai,
    }

    public enum BossKind
    {
        None,
        GiantSamurai,
        ShadowMaster,
    }

    /// <summary>
    /// Bir bölümün tüm verisi: harita blokları, düşmanlar, checkpoint'ler, görünüm ve zorluk.
    /// Oyun sahnesindeki <see cref="LevelBuilder"/> bu veriden bölümü kurar.
    /// </summary>
    [CreateAssetMenu(menuName = "Shadow Blade/Level Definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [Serializable]
        public struct Block
        {
            public float left;
            public float right;
            public float bottom;
            public float top;
            [Tooltip("Tek yönlü platform: altından geçilir, alttan zıplanıp çıkılır, aşağı+zıpla ile inilir.")]
            public bool oneWay;

            public Block(float left, float right, float bottom, float top, bool oneWay = false)
            {
                this.left = left;
                this.right = right;
                this.bottom = bottom;
                this.top = top;
                this.oneWay = oneWay;
            }
        }

        [Serializable]
        public struct EnemySpawn
        {
            public EnemyKind kind;
            [Tooltip("Düşmanın duracağı yer: x ve altındaki zeminin üst yüzeyi (y).")]
            public Vector2 position;
            public float patrolDistance;
        }

        [Header("Kimlik")]
        public string displayName = "Bölüm";
        [TextArea] public string subtitle;

        [Header("Harita")]
        [Tooltip("Oyuncunun başlangıcı: x ve ayağının bastığı zemin yüksekliği.")]
        public Vector2 playerStart = new Vector2(0f, -2f);
        public List<Block> blocks = new List<Block>();
        public List<Vector2> checkpoints = new List<Vector2>();
        [Tooltip("Bitiş kapısı (boss bölümünde kullanılmaz).")]
        public Vector2 goal;

        [Header("Düşmanlar")]
        public List<EnemySpawn> enemies = new List<EnemySpawn>();

        [Header("Boss")]
        public BossKind boss = BossKind.None;
        public Vector2 bossSpawn;
        [Tooltip("Boss arenasının sol ve sağ duvarları arasındaki zemin (x aralığı).")]
        public Vector2 arenaRange;

        [Header("Görünüm ve ses")]
        public Sprite background;
        public Color backgroundTint = Color.white;
        public Color hillsTint = Color.white;
        public Color groundColor = new Color(0.04f, 0.02f, 0.05f, 1f);
        public Color skyColor = new Color(0.98f, 0.82f, 0.7f);
        public AudioClip music;

        [Header("Zorluk")]
        [Tooltip("Düşman canı çarpanı (yukarı yuvarlanır).")]
        public float enemyHealthMultiplier = 1f;
        public float enemySpeedMultiplier = 1f;
        [Tooltip("Düşman saldırı bekleme süresi çarpanı; küçük = daha saldırgan.")]
        public float enemyCooldownMultiplier = 1f;

        public bool IsBossLevel => boss != BossKind.None;
    }
}
