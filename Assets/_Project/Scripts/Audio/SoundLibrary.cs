using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowBlade.Audio
{
    public enum SfxId
    {
        SwordSwing,
        SwordHit,
        KunaiThrow,
        KunaiHitWall,
        Jump,
        Land,
        Dash,
        Footstep,
        PlayerHurt,
        PlayerDeath,
        EnemyAttack,
        EnemyDeath,
        Checkpoint,
        UiClick,
        UiHover,
        Teleport, // sona eklendi: önceki değerlerin numaraları değişmesin
    }

    /// <summary>Her ses olayı için klipler, ses seviyesi ve rastgele perde aralığı.</summary>
    [CreateAssetMenu(menuName = "Shadow Blade/Sound Library")]
    public sealed class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public SfxId id;
            public AudioClip[] clips;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Her çalışta bu aralıkta rastgele perde; tekrar hissini azaltır.")]
            public Vector2 pitch = new Vector2(0.95f, 1.05f);
            [Tooltip("Aynı sesin bu süreden sık çalınması engellenir (saniye).")]
            public float minInterval = 0.03f;
        }

        public List<Entry> entries = new List<Entry>();
    }
}
