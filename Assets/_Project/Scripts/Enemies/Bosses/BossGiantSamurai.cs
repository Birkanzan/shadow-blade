using System.Collections;
using ShadowBlade.Audio;
using ShadowBlade.Core;
using UnityEngine;

namespace ShadowBlade.Enemies.Bosses
{
    /// <summary>
    /// 1. boss — Dev Samuray. Üç saldırısı var:
    /// <list type="bullet">
    /// <item>Kılıç kombosu: yakındayken ilerleyerek art arda savurur.</item>
    /// <item>Sıçrayış: oyuncunun üstüne atlar, indiği yerden iki yana şok dalgası yollar (zıplayarak kaçılır).</item>
    /// <item>Hücum: kırmızı yanıp söner, arena boyunca koşar; sonra kısa süre nefes alır (vurma fırsatı).</item>
    /// </list>
    /// İkinci aşamada daha hızlıdır, kombosu uzar ve iki dalga gönderir.
    /// </summary>
    public sealed class BossGiantSamurai : BossBase
    {
        [Header("Dev Samuray")]
        [SerializeField] private Shockwave shockwavePrefab;
        [SerializeField] private Vector2 swingOffset = new Vector2(1.9f, 0.2f);
        [SerializeField] private Vector2 swingSize = new Vector2(3.2f, 2.8f);
        [SerializeField, Min(0f)] private float chargeSpeed = 13f;
        [SerializeField, Min(0f)] private float leapVelocity = 17f;

        [Header("Süreler (saniye) — 1. aşama / 2. aşama")]
        [Tooltip("Saldırılar arası bekleme.")]
        [SerializeField] private PhaseTime idleTime = new PhaseTime(1.3f, 0.8f);
        [Tooltip("Kombo savuruşu öncesi kızarma uyarısı.")]
        [SerializeField] private PhaseTime comboTelegraph = new PhaseTime(0.45f, 0.32f);
        [SerializeField] private PhaseTime comboGap = new PhaseTime(0.28f, 0.18f);
        [Tooltip("Kombo sonrası nefes (oyuncunun vurma fırsatı).")]
        [SerializeField, Min(0f)] private float comboRecovery = 0.9f;
        [SerializeField, Min(0f)] private float leapTelegraph = 0.6f;
        [SerializeField, Min(0f)] private float secondWaveDelay = 0.7f;
        [SerializeField, Min(0f)] private float leapRecovery = 1.1f;
        [SerializeField] private PhaseTime chargeTelegraph = new PhaseTime(0.85f, 0.6f);
        [Tooltip("Hücum sonrası sersemleme (vurma fırsatı).")]
        [SerializeField] private PhaseTime chargeStun = new PhaseTime(1.5f, 1.1f);

        protected override IEnumerator Fight()
        {
            while (true)
            {
                yield return Idle(idleTime.Get(Phase2));
                float dist = DistanceToPlayer;
                int roll = Random.Range(0, 3);
                if (dist < 4.5f && roll != 2)
                    yield return Combo();
                else if (roll == 0 || dist > 10f)
                    yield return LeapSlam();
                else
                    yield return Charge();
            }
        }

        private IEnumerator Idle(float seconds)
        {
            FacePlayer();
            StopX();
            PlayAnim(IdleAnim);
            yield return new WaitForSeconds(seconds);
        }

        private IEnumerator Combo()
        {
            int hits = Phase2 ? 4 : 3;
            for (int i = 0; i < hits; i++)
            {
                FacePlayer();
                StopX();
                PlayAnim(AttackAnim, true);
                yield return Telegraph(comboTelegraph.Get(Phase2));
                // İleri adım ve savuruş
                body.linearVelocity = new Vector2(facing * 7f, body.linearVelocity.y);
                AudioManager.Play(SfxId.EnemyAttack);
                yield return new WaitForSeconds(0.08f);
                Strike(swingOffset, swingSize, 1);
                yield return new WaitForSeconds(0.07f);
                StopX();
                yield return new WaitForSeconds(comboGap.Get(Phase2));
            }
            yield return new WaitForSeconds(comboRecovery); // nefes: oyuncunun karşılık verme fırsatı
        }

        private IEnumerator LeapSlam()
        {
            FacePlayer();
            StopX();
            yield return Telegraph(leapTelegraph);

            float targetX = ClampToArena(player.position.x, 2f);
            float gravity = Mathf.Abs(Physics2D.gravity.y) * body.gravityScale;
            float airTime = 2f * leapVelocity / gravity;
            body.linearVelocity = new Vector2((targetX - transform.position.x) / airTime, leapVelocity);
            PlayAnim(JumpAnim, true);

            yield return new WaitForSeconds(0.15f);
            float timeout = Time.time + 3f;
            while (!IsGrounded() && Time.time < timeout)
            {
                if (body.linearVelocity.y < 0f)
                    PlayAnim(FallAnim);
                yield return null;
            }
            StopX();
            PlayAnim(IdleAnim, true);
            AudioManager.Play(SfxId.PlayerDeath, 1f);
            SpawnWaves();
            if (Phase2)
            {
                yield return new WaitForSeconds(secondWaveDelay);
                SpawnWaves();
            }
            yield return new WaitForSeconds(leapRecovery);
        }

        private void SpawnWaves()
        {
            if (shockwavePrefab == null)
                return;
            Vector2 at = new Vector2(transform.position.x, bodyCollider.bounds.min.y);
            foreach (float dir in new[] { -1f, 1f })
            {
                Shockwave w = Pool.Spawn(shockwavePrefab, at + new Vector2(dir * 1.2f, 0f), Quaternion.identity);
                w.Launch(dir, playerMask, groundMask, Phase2 ? 1.25f : 1f);
            }
        }

        private IEnumerator Charge()
        {
            FacePlayer();
            StopX();
            PlayAnim(RunAnim, true);
            animator.speed = 0f; // hücum öncesi donup kızarır
            yield return Telegraph(chargeTelegraph.Get(Phase2));
            animator.speed = 2f;

            float speed = chargeSpeed * (Phase2 ? 1.2f : 1f);
            float end = Time.time + 1.8f;
            while (Time.time < end)
            {
                body.linearVelocity = new Vector2(facing * speed, body.linearVelocity.y);
                float x = transform.position.x;
                if ((facing > 0f && x >= arenaMax - 1.5f) || (facing < 0f && x <= arenaMin + 1.5f))
                    break;
                yield return new WaitForFixedUpdate();
            }
            StopX();
            animator.speed = 1f;
            PlayAnim(IdleAnim, true);
            AudioManager.Play(SfxId.KunaiHitWall, 1f);
            yield return new WaitForSeconds(chargeStun.Get(Phase2)); // sersemledi
        }

        protected override void OnResetFight()
        {
            animator.speed = 1f;
        }
    }
}
