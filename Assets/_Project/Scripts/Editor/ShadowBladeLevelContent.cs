using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShadowBlade.Audio;
using ShadowBlade.Combat;
using ShadowBlade.Enemies;
using ShadowBlade.Enemies.Bosses;
using ShadowBlade.Levels;
using ShadowBlade.Player;
using ShadowBlade.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShadowBlade.EditorTools
{
    /// <summary>
    /// Bölüm içeriği: düşman/boss prefab'ları, checkpoint ve bitiş kapısı prefab'ları,
    /// 8 bölümün harita verisi ve oyun sahnesindeki LevelBuilder bağlantıları.
    /// </summary>
    public static partial class ShadowBladeLevelSetup
    {
        private const string LevelsDir = Root + "/Levels";
        private const string SquareSpriteGuid = "311925a002f4447b3a28927169b83ea6";

        private struct ContentPrefabs
        {
            public EnemyNinja Ninja;
            public EnemyNinja Thrower;
            public EnemyNinja Samurai;
            public Checkpoint Checkpoint;
            public LevelGoal Goal;
            public BossBase GiantSamurai;
            public BossBase ShadowMaster;
        }

        private static Sprite SquareSprite =>
            AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(SquareSpriteGuid)).OfType<Sprite>().FirstOrDefault();

        // ================= Prefab'ler =================

        private static ContentPrefabs BuildContentPrefabs(AnimatorController controller, Kunai kunai, int groundLayer, int playerLayer, int enemyLayer)
        {
            GameObject smoke = BuildSmokeBurstPrefab();
            var p = new ContentPrefabs();

            p.Ninja = BuildEnemyVariant("EnemyNinja", controller, groundLayer, playerLayer, enemyLayer,
                EnemyColor, new Color(1f, 0.08f, 0.08f), 1f, 2, so => { });

            p.Thrower = BuildEnemyVariant("EnemyKunaiThrower", controller, groundLayer, playerLayer, enemyLayer,
                new Color(0.12f, 0.05f, 0.22f), new Color(1f, 0.85f, 0.15f), 0.95f, 2, so =>
                {
                    so.FindProperty("ranged").boolValue = true;
                    so.FindProperty("projectilePrefab").objectReferenceValue = kunai;
                    so.FindProperty("attackAnimation").stringValue = "Throw";
                    so.FindProperty("detectRange").floatValue = 10f;
                    so.FindProperty("loseRange").floatValue = 13f;
                    so.FindProperty("windup").floatValue = 0.35f;
                    so.FindProperty("recovery").floatValue = 0.35f;
                    so.FindProperty("attackCooldown").floatValue = 1.6f;
                    so.FindProperty("chaseSpeed").floatValue = 3.5f;
                    so.FindProperty("patrolSpeed").floatValue = 1.5f;
                });

            p.Samurai = BuildEnemyVariant("EnemySamurai", controller, groundLayer, playerLayer, enemyLayer,
                new Color(0.28f, 0.03f, 0.04f), new Color(1f, 0.35f, 0.05f), 1.35f, 6, so =>
                {
                    so.FindProperty("knockbackImmune").boolValue = true;
                    so.FindProperty("patrolSpeed").floatValue = 1.2f;
                    so.FindProperty("chaseSpeed").floatValue = 2.4f;
                    so.FindProperty("attackRange").floatValue = 2.0f;
                    so.FindProperty("windup").floatValue = 0.6f;
                    so.FindProperty("recovery").floatValue = 0.6f;
                    so.FindProperty("attackCooldown").floatValue = 1.4f;
                    so.FindProperty("attackOffset").vector2Value = new Vector2(1.3f, 0.2f);
                    so.FindProperty("attackSize").vector2Value = new Vector2(2.5f, 2.2f);
                    so.FindProperty("animationSpeed").floatValue = 0.65f;
                    so.FindProperty("verticalTolerance").floatValue = 3f;
                });

            p.Checkpoint = BuildCheckpointPrefab();
            p.Goal = BuildGoalPrefab();

            Shockwave wave = BuildShockwavePrefab();
            SpriteFlash marker = BuildFlashPrefab("DangerMarker", VfxDir + "/Glow.png", new Color(1f, 0.15f, 0.2f, 0.9f), 0.8f, 0.5f, 1.1f);

            p.GiantSamurai = BuildBoss<BossGiantSamurai>("BossGiantSamurai", "Dev Samuray", controller, groundLayer, playerLayer, enemyLayer,
                new Color(0.3f, 0.02f, 0.05f), new Color(1f, 0.2f, 0.05f), 2.0f, 30, smoke, so =>
                {
                    so.FindProperty("shockwavePrefab").objectReferenceValue = wave;
                });

            p.ShadowMaster = BuildBoss<BossShadowMaster>("BossShadowMaster", "Gölge Usta", controller, groundLayer, playerLayer, enemyLayer,
                new Color(0.08f, 0.02f, 0.14f), new Color(0.75f, 0.35f, 1f), 1.15f, 36, smoke, so =>
                {
                    so.FindProperty("kunaiPrefab").objectReferenceValue = kunai;
                    so.FindProperty("dangerMarkerPrefab").objectReferenceValue = marker.gameObject;
                    so.FindProperty("clonePrefab").objectReferenceValue = p.Ninja;
                });

            return p;
        }

        private static GameObject NewCharacterRoot(string name, AnimatorController controller, int layer, Color color,
            Color eyeColor, float scale, out SpriteRenderer sr, out SpriteRenderer eyes, out Animator animator,
            out Rigidbody2D body, out CapsuleCollider2D capsule)
        {
            var root = new GameObject(name) { layer = layer };
            root.transform.localScale = Vector3.one * scale;

            body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 4f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            capsule = root.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.8f, 1.8f);
            capsule.direction = CapsuleDirection2D.Vertical;

            var visual = new GameObject("Visual") { layer = layer };
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, -0.9f, 0f);
            sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(NinjaDir + "/Idle__000.png");
            sr.color = color;
            sr.sortingOrder = 8;
            animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var eyesGo = new GameObject("Eyes") { layer = layer };
            eyesGo.transform.SetParent(root.transform, false);
            eyesGo.transform.localPosition = new Vector3(0.2f, 0.6f, 0f);
            eyesGo.transform.localScale = Vector3.one * 0.28f;
            eyes = eyesGo.AddComponent<SpriteRenderer>();
            eyes.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(VfxDir + "/Eyes.png");
            eyes.color = eyeColor;
            eyes.sortingOrder = 9;
            eyes.sharedMaterial = SpriteMaterial("EnemyEyes", null);
            return root;
        }

        private static EnemyNinja BuildEnemyVariant(string name, AnimatorController controller, int groundLayer, int playerLayer,
            int enemyLayer, Color color, Color eyeColor, float scale, int hp, Action<SerializedObject> configure)
        {
            Directory.CreateDirectory(PrefabDir);
            GameObject root = NewCharacterRoot(name, controller, enemyLayer, color, eyeColor, scale,
                out SpriteRenderer sr, out SpriteRenderer eyes, out Animator animator, out Rigidbody2D body, out CapsuleCollider2D capsule);

            var health = root.AddComponent<Health>();
            var hs = new SerializedObject(health);
            hs.FindProperty("maxHealth").intValue = hp;
            hs.FindProperty("invulnerabilityTime").floatValue = 0.1f;
            hs.ApplyModifiedPropertiesWithoutUndo();

            var enemy = root.AddComponent<EnemyNinja>();
            var es = new SerializedObject(enemy);
            es.FindProperty("body").objectReferenceValue = body;
            es.FindProperty("health").objectReferenceValue = health;
            es.FindProperty("bodyCollider").objectReferenceValue = capsule;
            es.FindProperty("sprite").objectReferenceValue = sr;
            es.FindProperty("animator").objectReferenceValue = animator;
            es.FindProperty("eyes").objectReferenceValue = eyes;
            es.FindProperty("groundMask").intValue = 1 << groundLayer;
            es.FindProperty("playerMask").intValue = 1 << playerLayer;
            configure(es);
            es.ApplyModifiedPropertiesWithoutUndo();

            return SavePrefab(root, name).GetComponent<EnemyNinja>();
        }

        private static BossBase BuildBoss<T>(string name, string displayName, AnimatorController controller, int groundLayer,
            int playerLayer, int enemyLayer, Color color, Color eyeColor, float scale, int hp, GameObject smoke,
            Action<SerializedObject> configure) where T : BossBase
        {
            GameObject root = NewCharacterRoot(name, controller, enemyLayer, color, eyeColor, scale,
                out SpriteRenderer sr, out SpriteRenderer eyes, out Animator animator, out Rigidbody2D body, out CapsuleCollider2D capsule);
            sr.sortingOrder = 9;
            eyes.sortingOrder = 10;
            eyes.transform.localScale = Vector3.one * 0.32f;

            var health = root.AddComponent<Health>();
            var hs = new SerializedObject(health);
            hs.FindProperty("maxHealth").intValue = hp;
            hs.FindProperty("invulnerabilityTime").floatValue = 0.05f;
            hs.ApplyModifiedPropertiesWithoutUndo();

            var boss = root.AddComponent<T>();
            var so = new SerializedObject(boss);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("body").objectReferenceValue = body;
            so.FindProperty("health").objectReferenceValue = health;
            so.FindProperty("bodyCollider").objectReferenceValue = capsule;
            so.FindProperty("sprite").objectReferenceValue = sr;
            so.FindProperty("animator").objectReferenceValue = animator;
            so.FindProperty("eyes").objectReferenceValue = eyes;
            so.FindProperty("groundMask").intValue = 1 << groundLayer;
            so.FindProperty("playerMask").intValue = 1 << playerLayer;
            so.FindProperty("smokePrefab").objectReferenceValue = smoke;
            configure(so);
            so.ApplyModifiedPropertiesWithoutUndo();

            return SavePrefab(root, name).GetComponent<BossBase>();
        }

        private static Shockwave BuildShockwavePrefab()
        {
            var root = new GameObject("Shockwave");
            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(root.transform, false);
            visualGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            visualGo.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            var sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(VfxDir + "/Slash.png");
            sr.color = new Color(1f, 0.35f, 0.4f, 1f);
            sr.sortingOrder = 12;
            sr.sharedMaterial = SpriteMaterial("FlashUnlit", null);
            var wave = root.AddComponent<Shockwave>();
            var so = new SerializedObject(wave);
            so.FindProperty("visual").objectReferenceValue = sr;
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(root, "Shockwave").GetComponent<Shockwave>();
        }

        private static Checkpoint BuildCheckpointPrefab()
        {
            Sprite square = SquareSprite;
            var cp = new GameObject("Checkpoint");
            var box = cp.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.2f, 3f);
            box.offset = new Vector2(0f, 1.5f);

            // Taş fener: direk, başlık ve ışık
            AddBlockChild(cp.transform, "Pole", square, new Vector3(0f, 0.7f, 0f), new Vector3(0.18f, 1.4f, 1f), Silhouette, 6);
            AddBlockChild(cp.transform, "Cap", square, new Vector3(0f, 1.95f, 0f), new Vector3(0.8f, 0.14f, 1f), Silhouette, 6);

            var glow = new GameObject("Glow");
            glow.transform.SetParent(cp.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var gsr = glow.AddComponent<SpriteRenderer>();
            gsr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(VfxDir + "/Glow.png");
            gsr.sharedMaterial = SpriteMaterial("CheckpointGlow", null);
            gsr.sortingOrder = 7;

            var checkpoint = cp.AddComponent<Checkpoint>();
            var so = new SerializedObject(checkpoint);
            so.FindProperty("glow").objectReferenceValue = gsr;
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(cp, "Checkpoint").GetComponent<Checkpoint>();
        }

        private static LevelGoal BuildGoalPrefab()
        {
            Sprite square = SquareSprite;
            var root = new GameObject("ToriiGoal");
            var box = root.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2.4f, 4f);
            box.offset = new Vector2(0f, 2f);

            Color red = new Color(0.78f, 0.12f, 0.16f, 1f);
            AddBlockChild(root.transform, "PostL", square, new Vector3(-1.15f, 1.8f, 0f), new Vector3(0.28f, 3.6f, 1f), red, 4);
            AddBlockChild(root.transform, "PostR", square, new Vector3(1.15f, 1.8f, 0f), new Vector3(0.28f, 3.6f, 1f), red, 4);
            AddBlockChild(root.transform, "Nuki", square, new Vector3(0f, 2.9f, 0f), new Vector3(2.8f, 0.2f, 1f), red, 4);
            AddBlockChild(root.transform, "Kasagi", square, new Vector3(0f, 3.75f, 0f), new Vector3(3.6f, 0.32f, 1f), Silhouette, 4);

            var glow = new GameObject("Glow");
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            glow.transform.localScale = new Vector3(1.8f, 2.6f, 1f);
            var gsr = glow.AddComponent<SpriteRenderer>();
            gsr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(VfxDir + "/Glow.png");
            gsr.color = new Color(1f, 0.85f, 0.55f, 0.55f);
            gsr.sharedMaterial = SpriteMaterial("CheckpointGlow", null);
            gsr.sortingOrder = 3;

            root.AddComponent<LevelGoal>();
            return SavePrefab(root, "ToriiGoal").GetComponent<LevelGoal>();
        }

        private static void AddBlockChild(Transform parent, string name, Sprite sprite, Vector3 pos, Vector3 scale, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
        }

        private static GameObject SavePrefab(GameObject root, string name)
        {
            Directory.CreateDirectory(PrefabDir);
            string path = $"{PrefabDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // ================= Bölüm verisi =================

        private static LevelDefinition.Block G(float x0, float x1) => new LevelDefinition.Block(x0, x1, -9f, -2f);
        private static LevelDefinition.Block P(float x0, float x1, float top) => new LevelDefinition.Block(x0, x1, top - 0.5f, top, true);
        private static LevelDefinition.Block W(float x0, float x1, float top) => new LevelDefinition.Block(x0, x1, -9f, top);

        private static LevelDefinition.EnemySpawn E(EnemyKind kind, float x, float groundTop, float patrol = 2.5f) =>
            new LevelDefinition.EnemySpawn { kind = kind, position = new Vector2(x, groundTop), patrolDistance = patrol };

        private const EnemyKind N = EnemyKind.Ninja;
        private const EnemyKind K = EnemyKind.KunaiThrower;
        private const EnemyKind S = EnemyKind.Samurai;

        private static LevelCatalog BuildLevelCatalog()
        {
            Directory.CreateDirectory(LevelsDir);
            Sprite bg1 = AssetDatabase.LoadAssetAtPath<Sprite>(BgDir + "/JapaneseBackground1.png");
            Sprite bg2 = AssetDatabase.LoadAssetAtPath<Sprite>(BgDir + "/JapaneseBackground2.png");
            Sprite bg3 = AssetDatabase.LoadAssetAtPath<Sprite>(BgDir + "/JapaneseBackground3.png");
            Sprite bg4 = AssetDatabase.LoadAssetAtPath<Sprite>(BgDir + "/JapaneseBackground4.png");
            AudioClip calm = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/EchoesoftheOldTemple.ogg");
            AudioClip night = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/TeaBeneaththePines.ogg");
            AudioClip battle = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/SteelandSpirit.ogg");

            var levels = new List<LevelDefinition>();

            // ---- 1. Kiraz Vadisi: temel zıplama, yalnızca kılıçlı ninjalar ----
            levels.Add(Level(1, "Kiraz Vadisi", "Kiraz çiçeklerinin altında yolculuk başlıyor.", bg2, Color.white, Color.white,
                new Color(0.98f, 0.82f, 0.7f), calm, 1f, 1f, 1f,
                new[] { W(-13, -12, 12), G(-12, 22), G(25, 48), P(30, 34, 0f), P(36, 40, 1.6f), G(52, 70), W(58, 59, -0.6f), G(74, 96), W(96, 97, 12) },
                new[] { E(N, 14, -2, 3), E(N, 42, -2, 3), E(N, 64, -2, 3), E(N, 84, -2, 3) },
                new[] { new Vector2(26, -2), new Vector2(53, -2), new Vector2(75, -2) },
                new Vector2(92, -2)));

            // ---- 2. Dağ Geçidi: basamaklı platformlar, kunai atıcılar ----
            levels.Add(Level(2, "Dağ Geçidi", "Uzaktan kunai atanlara dikkat et.", bg1, Color.white, new Color(0.85f, 0.9f, 1f),
                new Color(0.85f, 0.8f, 0.75f), calm, 1f, 1f, 1f,
                new[] { W(-13, -12, 12), G(-12, 14), P(17, 21, -0.2f), P(23, 27, 1.4f), P(29, 33, 3f), G(33, 56), G(60, 76), P(63, 67, 0.3f), G(80, 100), W(100, 101, 12) },
                new[] { E(N, 10, -2, 2), E(K, 31, 3f, 1f), E(N, 40, -2, 3), E(K, 52, -2, 2), E(K, 65, 0.3f, 1f), E(N, 72, -2, 2), E(N, 86, -2, 3), E(K, 94, -2, 2) },
                new[] { new Vector2(35, -2), new Vector2(61, -2), new Vector2(81, -2) },
                new Vector2(97, -2)));

            // ---- 3. Tapınak Bahçesi: ağır samuraylar ----
            levels.Add(Level(3, "Tapınak Bahçesi", "Ağır samuraylar geri tepmez; vur ve uzaklaş.", bg3, Color.white, Color.white,
                new Color(0.95f, 0.75f, 0.65f), calm, 1f, 1f, 1f,
                new[] { W(-13, -12, 12), G(-12, 20), G(24, 46), W(32, 33, -0.2f), P(48, 52, 0f), G(55, 80), P(62, 65, -0.2f), P(66, 72, 1.4f), G(84, 106), W(106, 107, 12) },
                new[] { E(N, 12, -2, 3), E(N, 28, -2, 2), E(S, 40, -2, 3), E(N, 60, -2, 2), E(K, 69, 1.4f, 1.5f), E(S, 76, -2, 2), E(N, 90, -2, 3), E(S, 98, -2, 3) },
                new[] { new Vector2(25, -2), new Vector2(56, -2), new Vector2(85, -2) },
                new Vector2(103, -2)));

            // ---- 4. BOSS: Dev Samuray ----
            levels.Add(BossLevel(4, "Dev Samuray", "Şok dalgalarının üstünden atla, hücumdan sonra vur.", BossKind.GiantSamurai,
                bg4, new Color(0.8f, 0.62f, 0.66f), new Color(0.6f, 0.3f, 0.4f), new Color(0.45f, 0.15f, 0.2f), battle));

            // ---- 5. Gece Köyü: zorluk artıyor ----
            levels.Add(Level(5, "Gece Köyü", "Boss'un ardından düşmanlar daha güçlü.", bg1, new Color(0.5f, 0.56f, 0.85f), new Color(0.4f, 0.35f, 0.6f),
                new Color(0.18f, 0.2f, 0.35f), night, 1.5f, 1.15f, 0.8f,
                new[] { W(-13, -12, 12), G(-12, 16), G(20, 38), P(41, 44, -0.5f), P(47, 50, 1f), P(53, 56, -0.5f), G(59, 80), W(70, 71, -0.4f), G(84, 110), P(88, 92, 0.3f), W(110, 111, 12) },
                new[] { E(N, 8, -2, 2), E(N, 26, -2, 2), E(K, 35, -2, 2), E(S, 65, -2, 2), E(N, 76, -2, 2), E(K, 90, 0.3f, 1f), E(N, 97, -2, 2), E(S, 104, -2, 2) },
                new[] { new Vector2(21, -2), new Vector2(60, -2), new Vector2(85, -2) },
                new Vector2(107, -2)));

            // ---- 6. Sisli Orman: dash / sis bombası gerektiren boşluklar ----
            levels.Add(Level(6, "Sisli Orman", "Geniş boşlukları dash (Shift) ya da sis bombası (L) ile aş.", bg4, new Color(0.75f, 0.7f, 0.9f), new Color(0.5f, 0.38f, 0.6f),
                new Color(0.55f, 0.5f, 0.65f), night, 1.6f, 1.2f, 0.75f,
                new[] { W(-13, -12, 12), G(-12, 15), G(22, 40), G(47, 52), G(59, 80), P(84, 88, 0.2f), G(92, 115), W(115, 116, 12) },
                new[] { E(N, 8, -2, 2), E(N, 28, -2, 2), E(K, 37, -2, 2), E(N, 50, -2, 1), E(S, 66, -2, 2), E(K, 76, -2, 2), E(N, 98, -2, 2), E(S, 105, -2, 2), E(K, 110, -2, 1) },
                new[] { new Vector2(23, -2), new Vector2(60, -2), new Vector2(93, -2) },
                new Vector2(113, -2)));

            // ---- 7. Kale Surları: yukarı tırmanış, kalabalık ----
            levels.Add(Level(7, "Kale Surları", "Surlara tırman; usta seni zirvede bekliyor.", bg3, new Color(1f, 0.7f, 0.65f), new Color(0.6f, 0.22f, 0.28f),
                new Color(0.9f, 0.5f, 0.4f), night, 1.8f, 1.25f, 0.7f,
                new[] { W(-13, -12, 12), G(-12, 18), P(20, 24, 0.2f), P(26, 30, 2f), P(32, 36, 3.8f), W(38, 60, 4f), G(64, 86), W(89, 93, 0f), W(95, 122, 1.6f), W(122, 123, 14) },
                new[] { E(N, 10, -2, 2), E(K, 34, 3.8f, 1f), E(N, 44, 4f, 3), E(S, 52, 4f, 3), E(K, 58, 4f, 1f), E(S, 70, -2, 2), E(N, 78, -2, 2), E(K, 100, 1.6f, 2), E(S, 108, 1.6f, 3), E(N, 115, 1.6f, 2) },
                new[] { new Vector2(39, 4), new Vector2(65, -2), new Vector2(96, 1.6f) },
                new Vector2(119, 1.6f)));

            // ---- 8. BOSS: Gölge Usta ----
            levels.Add(BossLevel(8, "Gölge Usta", "Kırmızı işaretlerden kaç, klonları hızlıca bitir.", BossKind.ShadowMaster,
                bg2, new Color(1f, 0.5f, 0.5f), new Color(0.4f, 0.12f, 0.18f), new Color(0.55f, 0.12f, 0.18f), battle));

            string catalogPath = LevelsDir + "/LevelCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(catalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<LevelCatalog>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }
            catalog.levels = levels;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static LevelDefinition LoadOrCreateLevel(int number)
        {
            string path = $"{LevelsDir}/Level{number:00}.asset";
            var def = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<LevelDefinition>();
                AssetDatabase.CreateAsset(def, path);
            }
            return def;
        }

        private static LevelDefinition Level(int number, string name, string subtitle, Sprite bg, Color bgTint, Color hillsTint,
            Color sky, AudioClip music, float hpMul, float speedMul, float cooldownMul,
            LevelDefinition.Block[] blocks, LevelDefinition.EnemySpawn[] enemies, Vector2[] checkpoints, Vector2 goal)
        {
            LevelDefinition def = LoadOrCreateLevel(number);
            def.displayName = name;
            def.subtitle = subtitle;
            def.playerStart = new Vector2(0f, -2f);
            def.blocks = blocks.ToList();
            def.enemies = enemies.ToList();
            def.checkpoints = checkpoints.ToList();
            def.goal = goal;
            def.boss = BossKind.None;
            def.background = bg;
            def.backgroundTint = bgTint;
            def.hillsTint = hillsTint;
            def.skyColor = sky;
            def.groundColor = Silhouette;
            def.music = music;
            def.enemyHealthMultiplier = hpMul;
            def.enemySpeedMultiplier = speedMul;
            def.enemyCooldownMultiplier = cooldownMul;
            EditorUtility.SetDirty(def);
            return def;
        }

        /// <summary>30 birim genişliğinde, engelsiz, iki yanı duvarlı boss arenası.</summary>
        private static LevelDefinition BossLevel(int number, string name, string subtitle, BossKind boss, Sprite bg,
            Color bgTint, Color hillsTint, Color sky, AudioClip music)
        {
            LevelDefinition def = LoadOrCreateLevel(number);
            def.displayName = name;
            def.subtitle = subtitle;
            def.playerStart = new Vector2(4f, -2f);
            def.blocks = new List<LevelDefinition.Block> { W(-3, 0, 14), G(0, 30), W(30, 33, 14) };
            def.enemies = new List<LevelDefinition.EnemySpawn>();
            def.checkpoints = new List<Vector2>();
            def.boss = boss;
            def.bossSpawn = new Vector2(24f, -2f);
            def.arenaRange = new Vector2(0f, 30f);
            def.background = bg;
            def.backgroundTint = bgTint;
            def.hillsTint = hillsTint;
            def.skyColor = sky;
            def.groundColor = Silhouette;
            def.music = music;
            def.enemyHealthMultiplier = 1f;
            def.enemySpeedMultiplier = 1f;
            def.enemyCooldownMultiplier = 1f;
            EditorUtility.SetDirty(def);
            return def;
        }

        // ================= Sahne =================

        /// <summary>Eski, sahneye gömülü bölüm nesnelerini kaldırır ve LevelBuilder'ı kurar.</summary>
        private static void SetupLevelBuilder(LevelCatalog catalog, ContentPrefabs prefabs, int groundLayer)
        {
            foreach (string n in new[] { "Level", "Enemies", "Checkpoints", "LevelBuilder" })
            {
                GameObject old = GameObject.Find(n);
                if (old != null)
                    Object.DestroyImmediate(old);
            }

            GameObject player = GameObject.Find("Player");
            var go = new GameObject("LevelBuilder");
            var builder = go.AddComponent<LevelBuilder>();
            var so = new SerializedObject(builder);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("player").objectReferenceValue = player.transform;
            so.FindProperty("respawn").objectReferenceValue = player.GetComponent<PlayerRespawn>();
            so.FindProperty("mainCamera").objectReferenceValue = Camera.main;
            so.FindProperty("farBackground").objectReferenceValue = GameObject.Find("Backgrounds/Far_Landscape").GetComponent<SpriteRenderer>();
            so.FindProperty("hills").objectReferenceValue = GameObject.Find("Backgrounds/Near_Hills").GetComponent<SpriteRenderer>();
            so.FindProperty("sceneMusic").objectReferenceValue = Object.FindAnyObjectByType<SceneMusic>();
            so.FindProperty("flow").objectReferenceValue = Object.FindAnyObjectByType<LevelFlowUI>();
            so.FindProperty("blockSprite").objectReferenceValue = SquareSprite;
            so.FindProperty("groundLayer").intValue = groundLayer;
            so.FindProperty("ninjaPrefab").objectReferenceValue = prefabs.Ninja;
            so.FindProperty("kunaiThrowerPrefab").objectReferenceValue = prefabs.Thrower;
            so.FindProperty("samuraiPrefab").objectReferenceValue = prefabs.Samurai;
            so.FindProperty("checkpointPrefab").objectReferenceValue = prefabs.Checkpoint;
            so.FindProperty("goalPrefab").objectReferenceValue = prefabs.Goal;
            so.FindProperty("giantSamuraiPrefab").objectReferenceValue = prefabs.GiantSamurai;
            so.FindProperty("shadowMasterPrefab").objectReferenceValue = prefabs.ShadowMaster;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
