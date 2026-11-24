using System.Collections;
using System.Collections.Generic;
using ShadowBlade.Audio;
using ShadowBlade.Combat;
using ShadowBlade.Core;
using UnityEngine;

namespace ShadowBlade.Enemies.Bosses
{
    /// <summary>
    /// 2. boss — Gölge Usta. Sürekli duman içinde ışınlanır. Saldırıları:
    /// <list type="bullet">
    /// <item>Kunai yelpazesi: oyuncuya doğru açılı kunai demeti.</item>
    /// <item>Kunai yağmuru: yerde kırmızı işaretler belirir, kısa süre sonra yukarıdan kunai düşer.</item>
    /// <item>Pusu: oyuncunun arkasında belirip kılıç savurur.</item>
    /// <item>Gölge klonları: tek vuruşta ölen ninjalar çağırır.</item>
    /// </list>
    /// İkinci aşamada daha çok kunai atar ve daha az bekler.
    /// </summary>
    public sealed class BossShadowMaster : BossBase
    {
        [Header("Gölge Usta")]
        [SerializeField] private Kunai kunaiPrefab;
        [SerializeField] private GameObject dangerMarkerPrefab;
        [SerializeField] private EnemyNinja clonePrefab;
        [SerializeField, Min(0)] private int maxClones = 2;
        [SerializeField] private Vector2 ambushOffset = new Vector2(1.1f, 0.1f);
        [SerializeField] private Vector2 ambushSize = new Vector2(2.2f, 2f);

        [Header("Süreler (saniye) — 1. aşama / 2. aşama")]
        [Tooltip("Işınlandıktan sonra saldırıya kadar bekleme.")]
        [SerializeField] private PhaseTime afterBlink = new PhaseTime(0.7f, 0.45f);
        [Tooltip("Saldırılar arası bekleme.")]
        [SerializeField] private PhaseTime betweenAttacks = new PhaseTime(1.3f, 0.8f);
        [Tooltip("Görünmez kalma süresi (ışınlanma).")]
        [SerializeField] private PhaseTime blinkHidden = new PhaseTime(0.35f, 0.2f);
        [SerializeField, Min(0f)] private float fanTelegraph = 0.45f;
        [Tooltip("Kırmızı işaretlerden kunai düşmesine kadar süre.")]
        [SerializeField] private PhaseTime rainWarning = new PhaseTime(1.05f, 0.85f);
        [SerializeField] private PhaseTime ambushTelegraph = new PhaseTime(0.5f, 0.38f);
        [SerializeField, Min(0f)] private float ambushRecovery = 0.8f;
        [SerializeField, Min(0f)] private float summonTelegraph = 0.5f;

        private readonly List<EnemyNinja> clones = new List<EnemyNinja>();
        private int cycle;

        protected override IEnumerator Fight()
        {
            while (true)
            {
                cycle++;
                yield return Blink(PickSpotAwayFromPlayer());
                yield return new WaitForSeconds(afterBlink.Get(Phase2));

                clones.RemoveAll(c => c == null);
                int roll = Random.Range(0, 3);
                if (cycle % 4 == 0 && clones.Count < maxClones)
                    yield return Summon();
                else if (roll == 0)
                    yield return KunaiFan();
                else if (roll == 1)
                    yield return KunaiRain();
                else
                    yield return Ambush();

                yield return new WaitForSeconds(betweenAttacks.Get(Phase2));
            }
        }

        private float PickSpotAwayFromPlayer()
        {
            float px = player != null ? player.position.x : transform.position.x;
            for (int i = 0; i < 8; i++)
            {
                float x = Random.Range(arenaMin + 2f, arenaMax - 2f);
                if (Mathf.Abs(x - px) > 5f)
                    return x;
            }
            return px < (arenaMin + arenaMax) * 0.5f ? arenaMax - 3f : arenaMin + 3f;
        }

        /// <summary>Duman bırakıp kaybolur, hedefte yeniden belirir.</summary>
        private IEnumerator Blink(float x)
        {
            SpawnSmoke(transform.position);
            AudioManager.Play(SfxId.Teleport);
            sprite.enabled = false;
            if (eyes != null)
                eyes.enabled = false;
            body.simulated = false; // görünmezken düşmesin ve vurulamasın
            yield return new WaitForSeconds(blinkHidden.Get(Phase2));

            Vector2 to = new Vector2(ClampToArena(x), floorY + bodyCollider.bounds.extents.y + 0.05f);
            body.simulated = true;
            body.position = to;
            transform.position = to;
            body.linearVelocity = Vector2.zero;
            SpawnSmoke(to);
            sprite.enabled = true;
            if (eyes != null)
                eyes.enabled = true;
            FacePlayer();
            PlayAnim(IdleAnim, true);
        }

        private IEnumerator KunaiFan()
        {
            FacePlayer();
            PlayAnim(ThrowAnim, true);
            yield return Telegraph(fanTelegraph);
            int count = Phase2 ? 5 : 3;
            float spread = 11f;
            Vector2 from = (Vector2)transform.position + new Vector2(0.5f * facing, 0.3f);
            Vector2 aim = ((Vector2)player.position + Vector2.up * 0.2f - from).normalized;
            float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            AudioManager.Play(SfxId.KunaiThrow);
            for (int i = 0; i < count; i++)
            {
                float a = (baseAngle + (i - (count - 1) * 0.5f) * spread) * Mathf.Deg2Rad;
                Kunai k = Pool.Spawn(kunaiPrefab, from, Quaternion.identity);
                k.Launch(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), playerMask | groundMask);
            }
            yield return new WaitForSeconds(0.4f);
            if (Phase2)
            {
                // İkinci demet: oyuncunun yeni konumuna
                yield return KunaiFanSecond(count);
            }
        }

        private IEnumerator KunaiFanSecond(int count)
        {
            FacePlayer();
            PlayAnim(ThrowAnim, true);
            yield return new WaitForSeconds(0.2f);
            Vector2 from = (Vector2)transform.position + new Vector2(0.5f * facing, 0.3f);
            Vector2 aim = ((Vector2)player.position - from).normalized;
            float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                float a = (baseAngle + (i - (count - 1) * 0.5f) * 14f) * Mathf.Deg2Rad;
                Kunai k = Pool.Spawn(kunaiPrefab, from, Quaternion.identity);
                k.Launch(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), playerMask | groundMask);
            }
            yield return new WaitForSeconds(0.3f);
        }

        private IEnumerator KunaiRain()
        {
            PlayAnim(ThrowAnim, true);
            int count = Phase2 ? 7 : 5;
            var spots = new List<float> { ClampToArena(player.position.x, 0.6f) };
            for (int i = 1; i < count; i++)
                spots.Add(ClampToArena(player.position.x + Random.Range(-7f, 7f), 0.6f));

            foreach (float x in spots)
                if (dangerMarkerPrefab != null)
                    Pool.Spawn(dangerMarkerPrefab, new Vector2(x, floorY + 0.15f), Quaternion.identity);
            yield return new WaitForSeconds(rainWarning.Get(Phase2));

            AudioManager.Play(SfxId.KunaiThrow);
            foreach (float x in spots)
            {
                Kunai k = Pool.Spawn(kunaiPrefab, new Vector2(x, floorY + 11f), Quaternion.identity);
                k.Launch(Vector2.down, playerMask | groundMask);
            }
            yield return new WaitForSeconds(0.6f);
        }

        private IEnumerator Ambush()
        {
            bool playerRight = playerMovement == null || playerMovement.IsFacingRight;
            // Oyuncunun sırtında belir
            float x = player.position.x + (playerRight ? -1.6f : 1.6f);
            yield return Blink(x);
            FacePlayer();
            PlayAnim(AttackAnim, true);
            yield return Telegraph(ambushTelegraph.Get(Phase2));
            AudioManager.Play(SfxId.EnemyAttack);
            Strike(ambushOffset, ambushSize, 1);
            yield return new WaitForSeconds(ambushRecovery);
        }

        private IEnumerator Summon()
        {
            PlayAnim(ThrowAnim, true);
            yield return Telegraph(summonTelegraph);
            int count = Phase2 ? 3 : 2;
            for (int i = 0; i < count && clones.Count < maxClones + (Phase2 ? 1 : 0); i++)
            {
                float x = i % 2 == 0 ? arenaMin + 2.5f : arenaMax - 2.5f;
                Vector2 at = new Vector2(x, floorY + 1.4f);
                SpawnSmoke(at);
                EnemyNinja clone = Instantiate(clonePrefab, at, Quaternion.identity);
                clone.GetComponent<Health>().SetMaxHealth(1);
                clone.SetTarget(player);
                clone.StartChasing();
                clones.Add(clone);
            }
            yield return new WaitForSeconds(0.6f);
        }

        protected override void OnResetFight()
        {
            foreach (EnemyNinja c in clones)
                if (c != null)
                    Destroy(c.gameObject);
            clones.Clear();
            cycle = 0;
            sprite.enabled = true;
            if (eyes != null)
                eyes.enabled = true;
            body.simulated = true;
        }
    }
}
