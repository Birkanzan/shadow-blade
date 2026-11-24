using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShadowBlade.CameraSystem;
using ShadowBlade.Combat;
using ShadowBlade.Enemies;
using ShadowBlade.Environment;
using ShadowBlade.Levels;
using ShadowBlade.Player;
using ShadowBlade.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShadowBlade.EditorTools
{
    /// <summary>
    /// İlk oynanabilir bölümü kurar: import ayarları, animasyonlar, Ground layer,
    /// siluet oyuncu, parallax arka plan, platformlar, kamera, dash efekti ve müzik.
    /// Tekrar çalıştırılabilir; kendi oluşturduğu nesneleri yeniden kurar.
    /// </summary>
    public static partial class ShadowBladeLevelSetup
    {
        private const string Root = "Assets/_Project";
        private const string NinjaDir = Root + "/Art/Characters/NinjaGirl";
        private const string BgDir = Root + "/Art/Backgrounds";
        private const string VfxDir = Root + "/Art/VFX";
        private const string AnimDir = Root + "/Animation/Player";
        private const string ScenePath = Root + "/Scenes/SampleScene.unity";
        private const string GroundLayerName = "Ground";
        private const float NinjaPpu = 280f; // Idle karesi 500 px → ~1.8 birim

        private static readonly Color Silhouette = new Color(0.04f, 0.02f, 0.05f, 1f);
        private static readonly Color EnemyColor = new Color(0.2f, 0.02f, 0.06f, 1f);

        // Her animasyonun kare boyutu farklı; pivot, karakterin ayak/kalça merkezine göre ölçüldü.
        // Böylece animasyon geçişlerinde karakter yerinde kalır.
        private static readonly Dictionary<string, Vector2> NinjaPivots = new Dictionary<string, Vector2>
        {
            ["Idle"] = new Vector2(0.538f, 0f),
            ["Run"] = new Vector2(0.395f, 0.002f),
            ["Jump"] = new Vector2(0.379f, 0f),
            ["Slide"] = new Vector2(0.518f, 0.007f),
            ["Attack"] = new Vector2(0.285f, 0.065f),
            ["Jump_Attack"] = new Vector2(0.330f, 0.005f),
            ["Throw"] = new Vector2(0.449f, 0f),
            ["Jump_Throw"] = new Vector2(0.482f, 0.002f),
            ["Dead"] = new Vector2(0.29f, 0.042f),
        };

        [MenuItem("Shadow Blade/Setup First Level")]
        public static void Run()
        {
            Directory.CreateDirectory(Root + "/Levels");
            ConfigureImports();
            ShadowBladeUiSetup.ConfigureImportsAndPlayer();
            AnimatorController controller = BuildAnimator();
            int groundLayer = EnsureLayer(GroundLayerName);
            int playerLayer = EnsureLayer("Player");
            int enemyLayer = EnsureLayer("Enemy");
            Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, true);

            BuildKunaiPrefab();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            // Sahne açılışı bellekteki asset nesnelerini boşaltabilir; referansları diskten yeniden yükle.
            Kunai kunaiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Kunai.prefab").GetComponent<Kunai>();
            controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimDir + "/Player.controller");
            SetupPlayer(controller, groundLayer);
            SetupPlayerCombat(kunaiPrefab, groundLayer, playerLayer, enemyLayer);

            // Bölümler artık veriden çalışma anında kuruluyor (LevelBuilder).
            ContentPrefabs prefabs = BuildContentPrefabs(controller, kunaiPrefab, groundLayer, playerLayer, enemyLayer);
            LevelCatalog catalog = BuildLevelCatalog();
            Camera cam = SetupCamera();
            SetupBackgrounds(cam);
            ShadowBladeUiSetup.SetupLevel();
            SetupLevelBuilder(catalog, prefabs, groundLayer);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            ShadowBladeUiSetup.SetupMenuScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Shadow Blade: bölüm ve ana menü kuruldu. Oyunu Menu sahnesinden başlatın.");
        }

        // ---------- Import ayarları ----------
        private static void ConfigureImports()
        {
            foreach (string path in Pngs(NinjaDir))
            {
                string file = Path.GetFileNameWithoutExtension(path);
                if (file == "Kunai")
                {
                    ConfigureSprite(path, 260f, new Vector2(0.5f, 0.5f));
                    continue;
                }
                string anim = file.Substring(0, file.LastIndexOf("__", System.StringComparison.Ordinal));
                ConfigureSprite(path, NinjaPpu, NinjaPivots.TryGetValue(anim, out Vector2 pivot) ? pivot : new Vector2(0.5f, 0f));
            }
            ConfigureSprite(Root + "/Art/UI_Heart.png", 100f, new Vector2(0.5f, 0.5f));
            foreach (string path in Pngs(BgDir))
                ConfigureSprite(path, 100f, new Vector2(0.5f, 0.5f));
            foreach (string path in Pngs(VfxDir))
            {
                // Kılıç izi ~2 birim boyunda olsun.
                float ppu = Path.GetFileNameWithoutExtension(path) == "Slash" ? 256f : 100f;
                ConfigureSprite(path, ppu, new Vector2(0.5f, 0.5f));
            }

            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio/Music" }))
            {
                var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                var s = imp.defaultSampleSettings;
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
            }
        }

        private static IEnumerable<string> Pngs(string dir) =>
            Directory.GetFiles(dir, "*.png").Select(p => p.Replace('\\', '/')).OrderBy(p => p);

        private static void ConfigureSprite(string path, float ppu, Vector2 pivot)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = ppu;
            imp.filterMode = FilterMode.Bilinear;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
        }

        // ---------- Animasyon ----------
        private static AnimatorController BuildAnimator()
        {
            Directory.CreateDirectory(AnimDir);
            var clips = new Dictionary<string, AnimationClip>
            {
                ["Idle"] = MakeClip("Idle", "Idle", 0, 10, 14f, true),
                ["Run"] = MakeClip("Run", "Run", 0, 10, 20f, true),
                ["Jump"] = MakeClip("Jump", "Jump", 0, 5, 14f, false),
                ["Fall"] = MakeClip("Fall", "Jump", 5, 5, 14f, false),
                ["Dash"] = MakeClip("Dash", "Slide", 0, 10, 40f, true),
                ["Attack"] = MakeClip("Attack", "Attack", 0, 10, 30f, false),
                ["JumpAttack"] = MakeClip("JumpAttack", "Jump_Attack", 0, 10, 30f, false),
                ["Throw"] = MakeClip("Throw", "Throw", 0, 10, 30f, false),
                ["JumpThrow"] = MakeClip("JumpThrow", "Jump_Throw", 0, 10, 30f, false),
                ["Dead"] = MakeClip("Dead", "Dead", 0, 10, 15f, false),
            };

            // Mevcut controller yerinde güncellenir; GUID değişmez ve prefab/sahne referansları kopmaz.
            string path = AnimDir + "/Player.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path)
                ?? AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in sm.states)
                sm.RemoveState(child.state);
            foreach (var kv in clips)
            {
                var state = sm.AddState(kv.Key);
                state.motion = kv.Value;
                if (kv.Key == "Idle")
                    sm.defaultState = state;
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimationClip MakeClip(string name, string prefix, int first, int count, float fps, bool loop)
        {
            var sprites = Enumerable.Range(first, count)
                .Select(i => AssetDatabase.LoadAssetAtPath<Sprite>($"{NinjaDir}/{prefix}__{i:000}.png"))
                .ToArray();

            // Var olan klip yerinde güncellenir (GUID korunur).
            string path = $"{AnimDir}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool isNew = clip == null;
            if (isNew)
                clip = new AnimationClip { name = name };
            clip.ClearCurves();
            foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                AnimationUtility.SetObjectReferenceCurve(clip, b, null);
            clip.frameRate = fps;
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (isNew)
                AssetDatabase.CreateAsset(clip, path);
            else
                EditorUtility.SetDirty(clip);
            return clip;
        }

        // ---------- Layer ----------
        private static int EnsureLayer(string layerName)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0)
                return existing;

            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 6; i < layers.arraySize; i++)
            {
                SerializedProperty p = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(p.stringValue))
                {
                    p.stringValue = layerName;
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                    return i;
                }
            }
            throw new System.InvalidOperationException("Boş layer bulunamadı.");
        }

        // ---------- Oyuncu ----------
        private static void SetupPlayer(AnimatorController controller, int groundLayer)
        {
            GameObject player = GameObject.Find("Player");
            var movement = player.GetComponent<PlayerMovement>();
            var body = player.GetComponent<Rigidbody2D>();
            var capsule = player.GetComponent<CapsuleCollider2D>();
            Transform visual = player.transform.Find("Visual");

            player.transform.position = new Vector3(-8f, -1.1f, 0f);

            // Görsel: ayaklar kapsülün altına otursun.
            float bottom = capsule.offset.y - capsule.size.y * 0.5f;
            visual.localPosition = new Vector3(0f, bottom, 0f);
            visual.localScale = Vector3.one;
            var sr = visual.GetComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(NinjaDir + "/Idle__000.png");
            sr.color = Silhouette;
            sr.sortingOrder = 10;

            var animator = visual.GetComponent<Animator>();
            if (animator == null)
                animator = visual.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var so = new SerializedObject(movement);
            so.FindProperty("groundLayer").intValue = 1 << groundLayer;
            so.FindProperty("characterSprite").objectReferenceValue = sr;
            so.FindProperty("spriteFacesRight").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            var pa = player.GetComponent<PlayerAnimator>();
            if (pa == null)
                pa = player.AddComponent<PlayerAnimator>();
            var paSo = new SerializedObject(pa);
            paSo.FindProperty("movement").objectReferenceValue = movement;
            paSo.FindProperty("body").objectReferenceValue = body;
            paSo.FindProperty("animator").objectReferenceValue = animator;
            paSo.ApplyModifiedPropertiesWithoutUndo();

            SetupDashEffect(player, movement);
        }

        private static void SetupDashEffect(GameObject player, PlayerMovement movement)
        {
            Transform old = player.transform.Find("DashFX");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            var fx = new GameObject("DashFX");
            fx.transform.SetParent(player.transform, false);

            // Duman patlaması
            var smokeGo = new GameObject("Smoke");
            smokeGo.transform.SetParent(fx.transform, false);
            smokeGo.transform.localPosition = new Vector3(0f, -0.4f, 0f);
            var ps = smokeGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.95f, 0.85f, 0.9f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.05f;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.2f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
            var psr = smokeGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = SpriteMaterial("DashSmoke", VfxDir + "/smoke_04.png");
            psr.sortingOrder = 9;

            // Dash izi
            var trailGo = new GameObject("Trail");
            trailGo.transform.SetParent(fx.transform, false);
            trailGo.transform.localPosition = new Vector3(0f, 0f, 0f);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.18f;
            trail.minVertexDistance = 0.05f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1.2f, 1f, 0f);
            var tg = new Gradient();
            tg.SetKeys(
                new[] { new GradientColorKey(new Color(0.25f, 0.05f, 0.2f), 0f), new GradientColorKey(new Color(0.9f, 0.3f, 0.5f), 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = tg;
            trail.sharedMaterial = SpriteMaterial("DashTrail", null);
            trail.sortingOrder = 9;
            trail.emitting = false;

            var effect = fx.AddComponent<DashEffect>();
            var so = new SerializedObject(effect);
            so.FindProperty("movement").objectReferenceValue = movement;
            so.FindProperty("burst").objectReferenceValue = ps;
            so.FindProperty("trail").objectReferenceValue = trail;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material SpriteMaterial(string name, string texturePath)
        {
            string path = $"{VfxDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (texturePath != null)
                mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Kamera ----------
        private static Camera SetupCamera()
        {
            Camera cam = Camera.main;
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.98f, 0.82f, 0.7f);

            GameObject player = GameObject.Find("Player");
            var follow = cam.GetComponent<CameraFollow2D>();
            if (follow == null)
                follow = cam.gameObject.AddComponent<CameraFollow2D>();
            var so = new SerializedObject(follow);
            so.FindProperty("target").objectReferenceValue = player.transform;
            so.FindProperty("targetMovement").objectReferenceValue = player.GetComponent<PlayerMovement>();
            so.FindProperty("minY").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();

            cam.transform.position = new Vector3(player.transform.position.x, 1.5f, -10f);
            return cam;
        }

        // ---------- Arka plan ----------
        private static void SetupBackgrounds(Camera cam)
        {
            GameObject old = GameObject.Find("Backgrounds");
            if (old != null)
                Object.DestroyImmediate(old);
            var root = new GameObject("Backgrounds");

            float camY = cam.transform.position.y;
            float camX = cam.transform.position.x;

            // Uzak manzara: ekranı dikeyde dolduracak kadar büyük
            var far = MakeLayer(root.transform, "Far_Landscape", BgDir + "/JapaneseBackground2.png", -100);
            float h = far.GetComponent<SpriteRenderer>().sprite.bounds.size.y;
            float scale = (cam.orthographicSize * 2f + 3f) / h;
            far.transform.localScale = Vector3.one * scale;
            far.transform.position = new Vector3(camX, camY, 20f);
            SetParallax(far, cam, 0.92f, 1f);

            // Yakın siluet tepeler
            var hills = MakeLayer(root.transform, "Near_Hills", BgDir + "/HillsSilhouette.png", -50);
            hills.transform.localScale = Vector3.one * 1.2f;
            hills.transform.position = new Vector3(camX, -0.6f - 2.56f * 1.2f, 10f); // görsel aşağı doğru uçurumla uzatıldı
            SetParallax(hills, cam, 0.6f, 0.6f);
        }

        private static GameObject MakeLayer(Transform parent, string name, string spritePath, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingOrder = order;
            return go;
        }

        private static void SetParallax(GameObject go, Camera cam, float x, float y)
        {
            var p = go.AddComponent<ParallaxLayer>();
            var so = new SerializedObject(p);
            so.FindProperty("cameraTransform").objectReferenceValue = cam.transform;
            so.FindProperty("parallaxX").floatValue = x;
            so.FindProperty("parallaxY").floatValue = y;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Savaş: prefab'ler ----------
        private const string PrefabDir = Root + "/Prefabs";

        private static Kunai BuildKunaiPrefab()
        {
            Directory.CreateDirectory(PrefabDir);
            var go = new GameObject("Kunai");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(NinjaDir + "/Kunai.png");
            sr.color = new Color(0.12f, 0.1f, 0.14f, 1f);
            sr.sortingOrder = 11;
            var kunai = go.AddComponent<Kunai>();
            var so = new SerializedObject(kunai);
            so.FindProperty("sprite").objectReferenceValue = sr;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/Kunai.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<Kunai>();
        }

        // ---------- Savaş: oyuncu ----------
        private static void SetupPlayerCombat(Kunai kunaiPrefab, int groundLayer, int playerLayer, int enemyLayer)
        {
            GameObject player = GameObject.Find("Player");
            foreach (Transform t in player.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = playerLayer;

            var input = player.GetComponent<PlayerInputReader>();
            var refs = AssetDatabase.LoadAllAssetsAtPath("Assets/InputSystem_Actions.inputactions")
                .OfType<InputActionReference>().ToList();
            var inSo = new SerializedObject(input);
            inSo.FindProperty("attackAction").objectReferenceValue = refs.FirstOrDefault(r => r.name == "Player/Attack");
            inSo.FindProperty("throwAction").objectReferenceValue = refs.FirstOrDefault(r => r.name == "Player/Throw");
            inSo.ApplyModifiedPropertiesWithoutUndo();

            var health = GetOrAdd<Health>(player);
            var hs = new SerializedObject(health);
            hs.FindProperty("maxHealth").intValue = 3;
            hs.FindProperty("invulnerabilityTime").floatValue = 0.9f;
            hs.ApplyModifiedPropertiesWithoutUndo();

            var movement = player.GetComponent<PlayerMovement>();
            var combat = GetOrAdd<PlayerCombat>(player);
            var cs = new SerializedObject(combat);
            cs.FindProperty("input").objectReferenceValue = input;
            cs.FindProperty("movement").objectReferenceValue = movement;
            cs.FindProperty("enemyMask").intValue = 1 << enemyLayer;
            cs.FindProperty("groundMask").intValue = 1 << groundLayer;
            cs.FindProperty("kunaiPrefab").objectReferenceValue = kunaiPrefab;
            cs.FindProperty("slashPrefab").objectReferenceValue = BuildFlashPrefab("SwordSlash", VfxDir + "/Slash.png",
                new Color(1f, 0.97f, 0.98f, 1f), 0.24f, 1.15f, 1.45f, new Color(0.95f, 0.15f, 0.35f, 0.9f));
            cs.FindProperty("slashOffset").vector2Value = new Vector2(0.95f, 0.15f);
            cs.FindProperty("hitSparkPrefab").objectReferenceValue = BuildFlashPrefab("HitSpark", VfxDir + "/Glow.png",
                new Color(1f, 0.95f, 0.85f, 1f), 0.12f, 0.4f, 1.3f);
            cs.ApplyModifiedPropertiesWithoutUndo();

            // Sis bombası: dash'ten uzak, duman içinde ışınlanma
            var teleport = GetOrAdd<PlayerTeleport>(player);
            var ts = new SerializedObject(teleport);
            ts.FindProperty("input").objectReferenceValue = input;
            ts.FindProperty("movement").objectReferenceValue = movement;
            ts.FindProperty("body").objectReferenceValue = player.GetComponent<Rigidbody2D>();
            ts.FindProperty("health").objectReferenceValue = health;
            ts.FindProperty("groundMask").intValue = 1 << groundLayer;
            ts.FindProperty("smokePrefab").objectReferenceValue = BuildSmokeBurstPrefab();
            ts.ApplyModifiedPropertiesWithoutUndo();

            var inSo2 = new SerializedObject(input);
            inSo2.FindProperty("teleportAction").objectReferenceValue = refs.FirstOrDefault(r => r.name == "Player/Teleport");
            inSo2.ApplyModifiedPropertiesWithoutUndo();

            var respawn = GetOrAdd<PlayerRespawn>(player);
            var rs = new SerializedObject(respawn);
            rs.FindProperty("health").objectReferenceValue = health;
            rs.FindProperty("movement").objectReferenceValue = movement;
            rs.FindProperty("combat").objectReferenceValue = combat;
            rs.FindProperty("body").objectReferenceValue = player.GetComponent<Rigidbody2D>();
            rs.FindProperty("visual").objectReferenceValue = player.transform.Find("Visual").GetComponent<SpriteRenderer>();
            rs.ApplyModifiedPropertiesWithoutUndo();

            var pa = player.GetComponent<PlayerAnimator>();
            var ps = new SerializedObject(pa);
            ps.FindProperty("combat").objectReferenceValue = combat;
            ps.FindProperty("respawn").objectReferenceValue = respawn;
            ps.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Efekt prefab'leri ----------
        private static SpriteFlash BuildFlashPrefab(string name, string spritePath, Color color, float lifetime, float startScale, float endScale,
            Color? glowColor = null)
        {
            Directory.CreateDirectory(PrefabDir);
            var go = new GameObject(name);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.color = color;
            sr.sortingOrder = 12;
            sr.sharedMaterial = SpriteMaterial("FlashUnlit", null);
            if (glowColor.HasValue)
            {
                // Arkada daha büyük renkli parıltı: açık gökyüzünde de iz belirgin olsun.
                var glow = new GameObject("Glow");
                glow.transform.SetParent(go.transform, false);
                glow.transform.localScale = new Vector3(1.25f, 1.15f, 1f);
                glow.transform.localPosition = new Vector3(-0.08f, 0f, 0f);
                var gsr = glow.AddComponent<SpriteRenderer>();
                gsr.sprite = sr.sprite;
                gsr.color = glowColor.Value;
                gsr.sortingOrder = 11;
                gsr.sharedMaterial = sr.sharedMaterial;
            }
            var flash = go.AddComponent<SpriteFlash>();
            var so = new SerializedObject(flash);
            so.FindProperty("lifetime").floatValue = lifetime;
            so.FindProperty("startScale").floatValue = startScale;
            so.FindProperty("endScale").floatValue = endScale;
            so.FindProperty("holdFraction").floatValue = 0.45f;
            so.ApplyModifiedPropertiesWithoutUndo();
            string path = $"{PrefabDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<SpriteFlash>();
        }

        private static GameObject BuildSmokeBurstPrefab()
        {
            Directory.CreateDirectory(PrefabDir);
            var go = new GameObject("SmokeBurst");
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.8f;
            main.loop = false;
            main.playOnAwake = true;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.7f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.92f, 0.88f, 0.95f, 0.9f), new Color(0.75f, 0.68f, 0.82f, 0.9f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.08f;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.5f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.5f));
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.dampen = 0.15f;
            limit.limit = 0.5f;
            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = SpriteMaterial("DashSmoke", VfxDir + "/smoke_04.png");
            psr.sortingOrder = 13; // oyuncunun önünde: ışınlanma anını örtsün

            string path = PrefabDir + "/SmokeBurst.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

    }
}
