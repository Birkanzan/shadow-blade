using System.Collections;
using ShadowBlade.Audio;
using ShadowBlade.Combat;
using ShadowBlade.Core;
using ShadowBlade.Enemies;
using ShadowBlade.Enemies.Bosses;
using ShadowBlade.Player;
using ShadowBlade.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowBlade.Levels
{
    /// <summary>
    /// Oyun sahnesi açılınca seçili bölümü verisinden kurar: zemin blokları, düşmanlar,
    /// checkpoint'ler, bitiş kapısı ya da boss, arka plan ve müzik. Bölüm bitince
    /// ilerlemeyi kaydeder ve sonraki bölüme geçişi yönetir.
    /// </summary>
    public sealed class LevelBuilder : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;
        [Tooltip("Editörde bu sahneyi doğrudan oynatırken belirli bir bölümü açmak için (-1 = kayıtlı bölüm).")]
        [SerializeField] private int editorLevelOverride = -1;

        [Header("Sahne referansları")]
        [SerializeField] private Transform player;
        [SerializeField] private PlayerRespawn respawn;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private SpriteRenderer farBackground;
        [SerializeField] private SpriteRenderer hills;
        [SerializeField] private SceneMusic sceneMusic;
        [SerializeField] private LevelFlowUI flow;

        [Header("Harita")]
        [SerializeField] private Sprite blockSprite;
        [SerializeField] private int groundLayer = 6;

        [Header("Prefab'ler")]
        [SerializeField] private EnemyNinja ninjaPrefab;
        [SerializeField] private EnemyNinja kunaiThrowerPrefab;
        [SerializeField] private EnemyNinja samuraiPrefab;
        [SerializeField] private Checkpoint checkpointPrefab;
        [SerializeField] private LevelGoal goalPrefab;
        [SerializeField] private BossBase giantSamuraiPrefab;
        [SerializeField] private BossBase shadowMasterPrefab;

        public int Index { get; private set; }
        public LevelDefinition Current { get; private set; }
        public int LevelCount => catalog != null ? catalog.Count : 0;

        [Header("Boss savaşı")]
        [SerializeField, Min(1)] private int bossFightPlayerHealth = 5;

        private BossBase boss;
        private bool completed;
        private readonly System.Collections.Generic.List<Health> enemyHealths = new System.Collections.Generic.List<Health>();

        /// <summary>Bölümde hâlâ yaşayan düşman sayısı.</summary>
        public int AliveEnemies
        {
            get
            {
                int n = 0;
                foreach (Health h in enemyHealths)
                    if (h != null && !h.IsDead)
                        n++;
                return n;
            }
        }

        private void Awake()
        {
            int requested = GameProgress.CurrentLevel;
#if UNITY_EDITOR
            if (editorLevelOverride >= 0)
                requested = editorLevelOverride;
#endif
            Index = Mathf.Clamp(requested, 0, Mathf.Max(0, LevelCount - 1));
            Current = catalog.Get(Index);
            if (Current == null)
            {
                Debug.LogError("LevelBuilder: bölüm kataloğu boş.", this);
                return;
            }

            BuildVisuals();
            BuildBlocks();
            BuildEnemies();
            BuildCheckpoints();
            BuildGoalOrBoss();
            PlacePlayer();

            if (sceneMusic != null)
                sceneMusic.SetClip(Current.music, 0.5f);
        }

        private void Start()
        {
            if (flow != null)
            {
                flow.Bind(this);
                flow.ShowIntro(Index, Current);
                if (boss != null)
                    flow.TrackBoss(boss);
            }
            if (respawn != null)
                respawn.Respawned += OnPlayerRespawned;
        }

        private void OnDestroy()
        {
            if (respawn != null)
                respawn.Respawned -= OnPlayerRespawned;
        }

        // ---------- Kurulum ----------
        private void BuildVisuals()
        {
            if (farBackground != null)
            {
                if (Current.background != null)
                    farBackground.sprite = Current.background;
                farBackground.color = Current.backgroundTint;
            }
            if (hills != null)
                hills.color = Current.hillsTint;
            if (mainCamera != null)
                mainCamera.backgroundColor = Current.skyColor;
        }

        private void BuildBlocks()
        {
            var rootGo = new GameObject("LevelGeometry");
            rootGo.layer = groundLayer;
            var root = rootGo.transform;
            // Katı bloklar tek bir CompositeCollider2D'de birleşir: bitişik kutuların
            // birleşim yerlerinde karakterin takılması (ghost collision) önlenir.
            var rootBody = rootGo.AddComponent<Rigidbody2D>();
            rootBody.bodyType = RigidbodyType2D.Static;
            var composite = rootGo.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Manual;
            int n = 0;
            foreach (LevelDefinition.Block b in Current.blocks)
            {
                var go = new GameObject("Block_" + n++);
                go.layer = groundLayer;
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3((b.left + b.right) * 0.5f, (b.bottom + b.top) * 0.5f, 0f);
                go.transform.localScale = new Vector3(b.right - b.left, b.top - b.bottom, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = blockSprite;
                sr.color = Current.groundColor;
                sr.sortingOrder = 5;
                var box = go.AddComponent<BoxCollider2D>();
                box.size = blockSprite != null ? (Vector2)blockSprite.bounds.size : Vector2.one;

                // İnce havada asılı basamaklar tek yönlü: altından geçilir / alttan zıplanıp çıkılır.
                // Eski kayıtlı bölümlerde alan yoksa ince, havada duran bloklar tek yönlü sayılır.
                bool oneWay = b.oneWay || (b.top - b.bottom <= 0.6f && b.bottom > -8f);
                if (oneWay)
                {
                    box.usedByEffector = true;
                    var eff = go.AddComponent<PlatformEffector2D>();
                    eff.useOneWay = true;
                    eff.surfaceArc = 160f;
                    eff.useSideFriction = false;
                    eff.useSideBounce = false;
                }
                else
                {
                    box.compositeOperation = Collider2D.CompositeOperation.Merge;
                }
            }
            composite.GenerateGeometry();
        }

        private void BuildEnemies()
        {
            var root = new GameObject("Enemies").transform;
            foreach (LevelDefinition.EnemySpawn s in Current.enemies)
            {
                EnemyNinja prefab = s.kind switch
                {
                    EnemyKind.KunaiThrower => kunaiThrowerPrefab,
                    EnemyKind.Samurai => samuraiPrefab,
                    _ => ninjaPrefab,
                };
                if (prefab == null)
                    continue;
                // Biraz yukarıda doğar ve zemine düşer; büyük düşmanlar da gömülmez.
                EnemyNinja e = Instantiate(prefab, new Vector3(s.position.x, s.position.y + 1.6f, 0f), Quaternion.identity, root);
                e.SetPatrolDistance(s.patrolDistance);
                e.SetTarget(player);
                ApplyDifficulty(e);
                var eh = e.GetComponent<Health>();
                if (eh != null)
                    enemyHealths.Add(eh);
            }
        }

        /// <summary>Verilen noktaya en yakın canlı düşman; yoksa false.</summary>
        public bool TryGetNearestEnemy(Vector2 from, out Vector2 position)
        {
            position = default;
            float best = float.MaxValue;
            foreach (Health h in enemyHealths)
            {
                if (h == null || h.IsDead)
                    continue;
                float d = ((Vector2)h.transform.position - from).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    position = h.transform.position;
                }
            }
            return best < float.MaxValue;
        }

        private void ApplyDifficulty(EnemyNinja e)
        {
            var h = e.GetComponent<Health>();
            if (h != null && !Mathf.Approximately(Current.enemyHealthMultiplier, 1f))
                h.SetMaxHealth(Mathf.CeilToInt(h.Max * Current.enemyHealthMultiplier));
            e.ApplyDifficulty(Current.enemySpeedMultiplier, Current.enemyCooldownMultiplier);
        }

        private void BuildCheckpoints()
        {
            if (checkpointPrefab == null)
                return;
            var root = new GameObject("Checkpoints").transform;
            foreach (Vector2 c in Current.checkpoints)
                Instantiate(checkpointPrefab, new Vector3(c.x, c.y, 0f), Quaternion.identity, root);
        }

        private void BuildGoalOrBoss()
        {
            if (Current.IsBossLevel)
            {
                BossBase prefab = Current.boss == BossKind.GiantSamurai ? giantSamuraiPrefab : shadowMasterPrefab;
                if (prefab == null)
                    return;
                boss = Instantiate(prefab, new Vector3(Current.bossSpawn.x, Current.bossSpawn.y + 2f, 0f), Quaternion.identity);
                boss.SetArena(Current.arenaRange.x, Current.arenaRange.y, Current.bossSpawn.y);
                if (player != null)
                    boss.SetTarget(player.GetComponent<PlayerMovement>());
                boss.Defeated += OnBossDefeated;
            }
            else if (goalPrefab != null)
            {
                LevelGoal goal = Instantiate(goalPrefab, new Vector3(Current.goal.x, Current.goal.y, 0f), Quaternion.identity);
                goal.Reached += OnGoalReached;
            }
        }

        private void PlacePlayer()
        {
            if (player == null)
                return;
            Vector3 start = new Vector3(Current.playerStart.x, Current.playerStart.y + 0.9f, 0f);
            player.position = start;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.position = start;
                body.linearVelocity = Vector2.zero;
            }
            if (respawn != null)
                respawn.SetCheckpoint(start, false);
            if (Current.IsBossLevel)
            {
                var ph = player.GetComponent<Health>();
                if (ph != null)
                    ph.SetMaxHealth(bossFightPlayerHealth);
            }
            if (mainCamera != null)
                mainCamera.transform.position = new Vector3(start.x, Mathf.Max(1f, start.y + 1.5f), mainCamera.transform.position.z);
        }

        // ---------- Akış ----------
        private void OnPlayerRespawned(bool fromDeath)
        {
            // Boss savaşında ölünce boss da baştan başlar.
            if (boss != null && fromDeath && !completed)
                boss.ResetFight();
        }

        private void OnGoalReached()
        {
            if (completed)
                return;
            int alive = AliveEnemies;
            if (alive > 0)
            {
                if (flow != null)
                    flow.ShowWarning($"Önce tüm düşmanları yen! ({alive} düşman kaldı)");
                return;
            }
            Complete();
        }

        private void OnBossDefeated()
        {
            StartCoroutine(CompleteAfter(2.2f));
        }

        private IEnumerator CompleteAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            Complete();
        }

        private void Complete()
        {
            if (completed)
                return;
            completed = true;
            GameProgress.CompleteLevel(Index, LevelCount);
            AudioManager.Play(SfxId.Checkpoint);
            if (flow != null)
                flow.ShowComplete(Index >= LevelCount - 1, Current.IsBossLevel);
        }

        public void LoadNextLevel()
        {
            GameProgress.CurrentLevel = Mathf.Min(Index + 1, LevelCount - 1);
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
