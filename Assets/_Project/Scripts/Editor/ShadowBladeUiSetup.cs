using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShadowBlade.Audio;
using ShadowBlade.Combat;
using ShadowBlade.Core;
using ShadowBlade.Player;
using ShadowBlade.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ShadowBlade.EditorTools
{
    /// <summary>
    /// Ses sistemi, 16:9 yatay mobil ayarları, dokunmatik tuşlar, duraklatma ve ana menüyü kurar.
    /// ShadowBladeLevelSetup.Run tarafından çağrılır.
    /// </summary>
    public static class ShadowBladeUiSetup
    {
        private const string Root = "Assets/_Project";
        private const string UiDir = Root + "/Art/UI";
        private const string SfxDir = Root + "/Audio/SFX";
        private const string MusicDir = Root + "/Audio/Music";
        private const string PrefabDir = Root + "/Prefabs";
        private const string MenuScenePath = Root + "/Scenes/Menu.unity";
        private const string LevelScenePath = Root + "/Scenes/SampleScene.unity";

        private static readonly Color PanelColor = new Color(0.06f, 0.03f, 0.07f, 0.88f);
        private static readonly Color Accent = new Color(0.86f, 0.22f, 0.36f, 1f);
        private static readonly Color HighlightColor = new Color(0.97f, 0.38f, 0.52f, 1f);
        private static readonly Color TextColor = new Color(0.98f, 0.94f, 0.9f, 1f);

        private const string TitleMaterialPath = UiDir + "/TitleText.mat";

        private static Sprite UiSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{UiDir}/{name}.png");

        // ================= Import ve proje ayarları =================

        public static void ConfigureImportsAndPlayer()
        {
            foreach (string path in Directory.GetFiles(UiDir, "*.png").Select(p => p.Replace('\\', '/')))
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.filterMode = FilterMode.Bilinear;
                imp.wrapMode = TextureWrapMode.Clamp;
                string file = Path.GetFileNameWithoutExtension(path);
                imp.spriteBorder = file.StartsWith("UI_Rounded") ? new Vector4(24, 24, 24, 24) : Vector4.zero;
                imp.SaveAndReimport();
            }

            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SfxDir }))
            {
                var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                var s = imp.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad; // kısa sesler: gecikmesiz çalsın
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                imp.defaultSampleSettings = s;
                imp.forceToMono = true;
                imp.SaveAndReimport();
            }

            // Mobil: yalnızca yatay; iki yatay yön arasında otomatik döner.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(LevelScenePath, true),
            };
        }

        // ================= Ses =================

        private static SoundLibrary BuildSoundLibrary()
        {
            string path = Root + "/Audio/SoundLibrary.asset";
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(path);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<SoundLibrary>();
                AssetDatabase.CreateAsset(lib, path);
            }

            lib.entries = new List<SoundLibrary.Entry>
            {
                Entry(SfxId.SwordSwing, 0.7f, 0.95f, 1.15f, "knifeSlice", "knifeSlice2"),
                Entry(SfxId.SwordHit, 0.9f, 0.9f, 1.1f, "impactPunch_heavy_000", "impactPunch_heavy_001", "impactPunch_heavy_002"),
                Entry(SfxId.KunaiThrow, 0.6f, 1.2f, 1.4f, "drawKnife1", "drawKnife2", "drawKnife3"),
                Entry(SfxId.KunaiHitWall, 0.6f, 1.1f, 1.3f, "impactMetal_light_000", "impactMetal_light_001"),
                Entry(SfxId.Jump, 0.55f, 1.05f, 1.2f, "cloth1", "cloth2"),
                Entry(SfxId.Land, 0.8f, 0.8f, 0.95f, "footstep_grass_000", "footstep_grass_001"),
                Entry(SfxId.Dash, 0.75f, 1.3f, 1.5f, "cloth3", "cloth4"),
                Entry(SfxId.Footstep, 0.35f, 0.95f, 1.1f, "footstep_grass_000", "footstep_grass_001", "footstep_grass_002", "footstep_grass_003", "footstep_grass_004"),
                Entry(SfxId.PlayerHurt, 0.9f, 0.95f, 1.05f, "impactPunch_medium_000", "impactPunch_medium_001"),
                Entry(SfxId.PlayerDeath, 1f, 0.7f, 0.8f, "impactSoft_heavy_000", "impactSoft_heavy_001"),
                Entry(SfxId.EnemyAttack, 0.6f, 0.8f, 0.95f, "knifeSlice", "knifeSlice2"),
                Entry(SfxId.EnemyDeath, 0.9f, 0.85f, 1f, "impactSoft_heavy_000", "impactSoft_heavy_001"),
                Entry(SfxId.Checkpoint, 0.6f, 1f, 1f, "impactBell_heavy_000", "impactBell_heavy_001"),
                Entry(SfxId.UiClick, 0.7f, 1f, 1f, "click1", "click2"),
                Entry(SfxId.UiHover, 0.35f, 1f, 1.05f, "rollover2"),
                Entry(SfxId.Teleport, 0.9f, 0.6f, 0.75f, "cloth3", "cloth4"),
            };
            lib.entries.First(e => e.id == SfxId.Footstep).minInterval = 0.12f;
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }

        private static SoundLibrary.Entry Entry(SfxId id, float volume, float pitchMin, float pitchMax, params string[] clipNames)
        {
            return new SoundLibrary.Entry
            {
                id = id,
                volume = volume,
                pitch = new Vector2(pitchMin, pitchMax),
                clips = clipNames.Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxDir}/{n}.ogg")).Where(c => c != null).ToArray(),
            };
        }

        private static GameObject BuildAudioManagerPrefab()
        {
            SoundLibrary lib = BuildSoundLibrary();
            Directory.CreateDirectory(PrefabDir);
            string path = PrefabDir + "/AudioManager.prefab";
            var go = new GameObject("AudioManager");
            var am = go.AddComponent<AudioManager>();
            var so = new SerializedObject(am);
            so.FindProperty("library").objectReferenceValue = lib;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>Sahnedeki eski ses nesnelerini temizleyip AudioManager ve sahne müziğini ekler.</summary>
        private static void SetupSceneAudio(string musicFile, float volume)
        {
            foreach (string n in new[] { "Music", "AudioManager", "SceneMusic" })
            {
                GameObject old = GameObject.Find(n);
                if (old != null)
                    Object.DestroyImmediate(old);
            }
            GameObject prefab = BuildAudioManagerPrefab();
            PrefabUtility.InstantiatePrefab(prefab);

            var music = new GameObject("SceneMusic");
            var sm = music.AddComponent<SceneMusic>();
            var so = new SerializedObject(sm);
            so.FindProperty("clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{MusicDir}/{musicFile}");
            so.FindProperty("volume").floatValue = volume;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ================= Bölüm sahnesi =================

        /// <summary>Açık olan bölüm sahnesine ses, kamera oranı, HUD, dokunmatik tuşlar ve duraklatma ekler.</summary>
        public static void SetupLevel()
        {
            SetupSceneAudio("EchoesoftheOldTemple.ogg", 0.5f);
            EnsureEventSystem();
            EnsureFixedAspect(Camera.main);

            GameObject player = GameObject.Find("Player");
            var sfx = player.GetComponent<PlayerSfx>();
            if (sfx == null)
                sfx = player.AddComponent<PlayerSfx>();
            var sfxSo = new SerializedObject(sfx);
            sfxSo.FindProperty("movement").objectReferenceValue = player.GetComponent<PlayerMovement>();
            sfxSo.FindProperty("combat").objectReferenceValue = player.GetComponent<PlayerCombat>();
            sfxSo.FindProperty("respawn").objectReferenceValue = player.GetComponent<PlayerRespawn>();
            sfxSo.FindProperty("health").objectReferenceValue = player.GetComponent<Health>();
            sfxSo.FindProperty("body").objectReferenceValue = player.GetComponent<Rigidbody2D>();
            sfxSo.ApplyModifiedPropertiesWithoutUndo();

            foreach (string n in new[] { "HUD", "TouchControls", "PauseOverlay", "LevelFlow" })
            {
                GameObject old = GameObject.Find(n);
                if (old != null)
                    Object.DestroyImmediate(old);
            }

            // --- HUD: kalpler ve duraklat düğmesi ---
            Canvas hud = CreateCanvas("HUD", 0);
            RectTransform hudSafe = CreateSafeArea(hud.transform);

            var hearts = NewUi("Hearts", hudSafe);
            hearts.anchorMin = hearts.anchorMax = hearts.pivot = new Vector2(0f, 1f);
            hearts.anchoredPosition = new Vector2(40f, -36f);
            hearts.sizeDelta = new Vector2(400f, 56f);
            var layout = hearts.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var hudComp = hud.gameObject.AddComponent<HealthHud>();
            var hudSo = new SerializedObject(hudComp);
            hudSo.FindProperty("target").objectReferenceValue = player.GetComponent<Health>();
            hudSo.FindProperty("container").objectReferenceValue = hearts;
            hudSo.FindProperty("heartSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/UI_Heart.png");
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            Button pauseButton = CreateIconButton("PauseButton", hudSafe, "Icon_Pause", 110f);
            var pbRt = (RectTransform)pauseButton.transform;
            pbRt.anchorMin = pbRt.anchorMax = pbRt.pivot = new Vector2(1f, 1f);
            pbRt.anchoredPosition = new Vector2(-36f, -28f);

            // --- Dokunmatik tuşlar ---
            Canvas touch = CreateCanvas("TouchControls", 5);
            touch.gameObject.AddComponent<TouchControls>();
            RectTransform touchSafe = CreateSafeArea(touch.transform);
            CreateTouchButton("Left", touchSafe, "Icon_Left", "<Keyboard>/a", new Vector2(0f, 0f), new Vector2(150f, 160f), 190f);
            CreateTouchButton("Right", touchSafe, "Icon_Right", "<Keyboard>/d", new Vector2(0f, 0f), new Vector2(370f, 160f), 190f);
            CreateTouchButton("Jump", touchSafe, "Icon_Jump", "<Keyboard>/space", new Vector2(1f, 0f), new Vector2(-160f, 165f), 215f);
            CreateTouchButton("Attack", touchSafe, "Icon_Sword", "<Keyboard>/j", new Vector2(1f, 0f), new Vector2(-395f, 120f), 175f);
            CreateTouchButton("Throw", touchSafe, "Icon_Kunai", "<Keyboard>/k", new Vector2(1f, 0f), new Vector2(-385f, 330f), 145f);
            CreateTouchButton("Dash", touchSafe, "Icon_Dash", "<Keyboard>/leftShift", new Vector2(1f, 0f), new Vector2(-165f, 395f), 145f);
            CreateTouchButton("SmokeBomb", touchSafe, "Icon_Smoke", "<Keyboard>/l", new Vector2(1f, 0f), new Vector2(-590f, 170f), 145f);

            // --- Duraklatma ekranı ---
            Canvas overlay = CreateCanvas("PauseOverlay", 20);
            var pauseRoot = NewUi("PauseRoot", overlay.transform);
            Stretch(pauseRoot);
            var dim = pauseRoot.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.6f);

            RectTransform box = CreatePanel("MainBox", pauseRoot, new Vector2(640f, 600f));
            AddTitle(box, "DURAKLATILDI", 64, new Vector2(0f, -70f));
            Button resume = CreateTextButton("Resume", box, "DEVAM", new Vector2(0f, -200f));
            Button settingsBtn = CreateTextButton("Settings", box, "AYARLAR", new Vector2(0f, -320f));
            Button toMenu = CreateTextButton("MainMenu", box, "ANA MENÜ", new Vector2(0f, -440f));
            SettingsPanel settings = CreateSettingsPanel(pauseRoot);

            var pause = overlay.gameObject.AddComponent<PauseMenu>();
            var ps = new SerializedObject(pause);
            ps.FindProperty("playerInput").objectReferenceValue = player.GetComponent<PlayerInputReader>();
            ps.FindProperty("pauseRoot").objectReferenceValue = pauseRoot.gameObject;
            ps.FindProperty("mainBox").objectReferenceValue = box.gameObject;
            ps.FindProperty("settingsPanel").objectReferenceValue = settings;
            ps.FindProperty("pauseButton").objectReferenceValue = pauseButton;
            ps.FindProperty("resumeButton").objectReferenceValue = resume;
            ps.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            ps.FindProperty("mainMenuButton").objectReferenceValue = toMenu;
            ps.FindProperty("touchControls").objectReferenceValue = touch.gameObject;
            ps.ApplyModifiedPropertiesWithoutUndo();

            BuildLevelFlowUi(player, pause, touch.gameObject);
        }

        /// <summary>Bölüm başlığı, boss can çubuğu ve bölüm sonu ekranı.</summary>
        private static void BuildLevelFlowUi(GameObject player, PauseMenu pause, GameObject touch)
        {
            Canvas canvas = CreateCanvas("LevelFlow", 15);
            RectTransform safe = CreateSafeArea(canvas.transform);

            // Bölüm başlığı (ortada, kendiliğinden kaybolur)
            var intro = NewUi("Intro", safe);
            Place(intro, new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(1400f, 300f));
            var introGroup = intro.gameObject.AddComponent<CanvasGroup>();
            introGroup.blocksRaycasts = false;
            introGroup.interactable = false;
            TextMeshProUGUI number = AddText(intro, "Number", "BÖLÜM 1", 40, FontStyles.Bold, TextAlignmentOptions.Center);
            number.characterSpacing = 20f;
            Place(number.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1400f, 60f));
            TextMeshProUGUI title = AddText(intro, "Title", "KİRAZ VADİSİ", 104, FontStyles.Bold, TextAlignmentOptions.Center);
            title.fontSharedMaterial = TitleMaterial(title.font);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -85f), new Vector2(1400f, 130f));
            TextMeshProUGUI subtitle = AddText(intro, "Subtitle", "", 34, FontStyles.Italic, TextAlignmentOptions.Center);
            subtitle.color = new Color(TextColor.r, TextColor.g, TextColor.b, 0.85f);
            Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(1400f, 50f));

            // Boss can çubuğu (üstte ortada)
            var bossBar = NewUi("BossBar", safe);
            Place(bossBar, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(960f, 90f));
            TextMeshProUGUI bossName = AddText(bossBar, "Name", "BOSS", 36, FontStyles.Bold, TextAlignmentOptions.Center);
            bossName.characterSpacing = 12f;
            Place(bossName.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(960f, 44f));
            var barBg = NewUi("Background", bossBar);
            Place(barBg, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(960f, 30f));
            var bgImg = barBg.gameObject.AddComponent<Image>();
            bgImg.sprite = UiSprite("UI_Rounded");
            bgImg.type = Image.Type.Sliced;
            bgImg.pixelsPerUnitMultiplier = 3f;
            bgImg.color = new Color(0.05f, 0.02f, 0.06f, 0.85f);
            var fill = NewUi("Fill", barBg);
            Stretch(fill);
            fill.offsetMin = new Vector2(5f, 5f);
            fill.offsetMax = new Vector2(-5f, -5f);
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.sprite = UiSprite("UI_Rounded");
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = 0;
            fillImg.color = new Color(0.9f, 0.15f, 0.25f, 1f);

            // Bölüm sonu ekranı
            var complete = NewUi("Complete", canvas.transform);
            Stretch(complete);
            var dim = complete.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);
            RectTransform box = CreatePanel("Box", complete, new Vector2(820f, 520f));
            TextMeshProUGUI cTitle = AddText(box, "Title", "BÖLÜM TAMAMLANDI", 66, FontStyles.Bold, TextAlignmentOptions.Center);
            cTitle.fontSharedMaterial = TitleMaterial(cTitle.font);
            Place(cTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(800f, 90f));
            TextMeshProUGUI cSub = AddText(box, "Subtitle", "", 34, FontStyles.Normal, TextAlignmentOptions.Center);
            Place(cSub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(800f, 50f));
            Button next = CreateTextButton("Next", box, "SONRAKİ BÖLÜM", new Vector2(0f, -250f));
            Button menu = CreateTextButton("Menu", box, "ANA MENÜ", new Vector2(0f, -370f));

            var flow = canvas.gameObject.AddComponent<LevelFlowUI>();
            var so = new SerializedObject(flow);
            so.FindProperty("introGroup").objectReferenceValue = introGroup;
            so.FindProperty("introNumber").objectReferenceValue = number;
            so.FindProperty("introTitle").objectReferenceValue = title;
            so.FindProperty("introSubtitle").objectReferenceValue = subtitle;
            so.FindProperty("bossBar").objectReferenceValue = bossBar.gameObject;
            so.FindProperty("bossName").objectReferenceValue = bossName;
            so.FindProperty("bossFill").objectReferenceValue = fillImg;
            so.FindProperty("completePanel").objectReferenceValue = complete.gameObject;
            so.FindProperty("completeTitle").objectReferenceValue = cTitle;
            so.FindProperty("completeSubtitle").objectReferenceValue = cSub;
            so.FindProperty("nextButton").objectReferenceValue = next;
            so.FindProperty("menuButton").objectReferenceValue = menu;
            so.FindProperty("playerInput").objectReferenceValue = player.GetComponent<PlayerInputReader>();
            so.FindProperty("pauseMenu").objectReferenceValue = pause;
            so.FindProperty("touchControls").objectReferenceValue = touch;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Ana menüde 8 bölümlük seçim ekranı.</summary>
        private static LevelSelectPanel CreateLevelSelectPanel(Transform parent)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ShadowBlade.Levels.LevelCatalog>(Root + "/Levels/LevelCatalog.asset");
            RectTransform panel = CreatePanel("LevelSelect", parent, new Vector2(1300f, 760f));
            AddTitle(panel, "BÖLÜM SEÇ", 64, new Vector2(0f, -70f));

            int count = catalog != null ? catalog.Count : 8;
            var buttons = new Button[count];
            var locks = new GameObject[count];
            Vector2 cell = new Vector2(280f, 200f);
            for (int i = 0; i < count; i++)
            {
                int col = i % 4, row = i / 4;
                var level = catalog != null ? catalog.Get(i) : null;
                bool bossLevel = level != null && level.IsBossLevel;

                var rt = NewUi("Level" + (i + 1), panel);
                Place(rt, new Vector2(0.5f, 1f), new Vector2((col - 1.5f) * (cell.x + 24f), -170f - row * (cell.y + 24f) - cell.y * 0.5f), cell);
                rt.pivot = new Vector2(0.5f, 0.5f);
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = UiSprite("UI_Rounded");
                img.type = Image.Type.Sliced;
                var b = rt.gameObject.AddComponent<Button>();
                b.targetGraphic = img;
                var colors = ButtonColors();
                if (bossLevel)
                    colors.normalColor = new Color(0.35f, 0.05f, 0.1f, 0.9f);
                b.colors = colors;
                rt.gameObject.AddComponent<UiButtonSound>();

                TextMeshProUGUI num = AddText(rt, "Number", (i + 1).ToString(), 76, FontStyles.Bold, TextAlignmentOptions.Center);
                Place(num.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(cell.x, 90f));
                string label = level != null ? TextUtil.ToUpperTr(level.displayName) : "";
                TextMeshProUGUI name = AddText(rt, "Name", bossLevel ? "BOSS\n" + label : label, 24, FontStyles.Bold, TextAlignmentOptions.Center);
                name.textWrappingMode = TextWrappingModes.Normal;
                Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(cell.x - 20f, 70f));
                if (bossLevel)
                    name.color = new Color(1f, 0.6f, 0.65f);

                var lockRt = NewUi("Lock", rt);
                Stretch(lockRt);
                var lockBg = lockRt.gameObject.AddComponent<Image>();
                lockBg.sprite = UiSprite("UI_Rounded");
                lockBg.type = Image.Type.Sliced;
                lockBg.color = new Color(0.02f, 0.01f, 0.03f, 0.75f);
                lockBg.raycastTarget = false;
                var icon = NewUi("Icon", lockRt);
                Place(icon, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 80f));
                icon.pivot = new Vector2(0.5f, 0.5f);
                var iconImg = icon.gameObject.AddComponent<Image>();
                iconImg.sprite = UiSprite("Icon_Lock");
                iconImg.raycastTarget = false;
                iconImg.color = new Color(1f, 1f, 1f, 0.8f);

                buttons[i] = b;
                locks[i] = lockRt.gameObject;
            }

            Button back = CreateTextButton("Back", panel, "GERİ", new Vector2(0f, -640f));

            var sp = panel.gameObject.AddComponent<LevelSelectPanel>();
            var so = new SerializedObject(sp);
            so.FindProperty("gameScene").stringValue = Path.GetFileNameWithoutExtension(LevelScenePath);
            var bArr = so.FindProperty("levelButtons");
            bArr.arraySize = count;
            var lArr = so.FindProperty("lockIcons");
            lArr.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                bArr.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
                lArr.GetArrayElementAtIndex(i).objectReferenceValue = locks[i];
            }
            so.FindProperty("backButton").objectReferenceValue = back;
            so.ApplyModifiedPropertiesWithoutUndo();
            return sp;
        }

        // ================= Ana menü sahnesi =================

        public static void SetupMenuScene()
        {
            var scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            foreach (string n in new[] { "MenuWorld", "MenuCanvas", "EventSystem" })
            {
                GameObject old = GameObject.Find(n);
                if (old != null)
                    Object.DestroyImmediate(old);
            }

            Camera cam = Camera.main;
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.05f, 0.1f);
            EnsureFixedAspect(cam);
            SetupSceneAudio("TeaBeneaththePines.ogg", 0.5f);
            EnsureEventSystem();

            // --- Arka plan dünyası ---
            var world = new GameObject("MenuWorld").transform;
            var bg = WorldSprite("Painting", world, Root + "/Art/Backgrounds/JapaneseBackground3.png", -100);
            float scale = 21.6f / bg.sprite.bounds.size.x;
            bg.transform.localScale = Vector3.one * scale;
            bg.transform.position = new Vector3(0f, 0.6f, 5f);

            var hills = WorldSprite("Hills", world, Root + "/Art/Backgrounds/HillsSilhouette.png", -50);
            hills.transform.localScale = Vector3.one * 1.2f;
            hills.transform.position = new Vector3(0f, -6.4f, 2f);

            // Ninjanın durduğu kaya
            Sprite square = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath("311925a002f4447b3a28927169b83ea6"))
                .OfType<Sprite>().FirstOrDefault();
            var ledge = new GameObject("Ledge");
            ledge.transform.SetParent(world, false);
            // Ninja açık renkli dağın önünde dursun diye yüksek bir kayalık
            ledge.transform.position = new Vector3(2.4f, -3.6f, 0f);
            ledge.transform.localScale = new Vector3(3.4f, 7.2f, 1f);
            var lsr = ledge.AddComponent<SpriteRenderer>();
            lsr.sprite = square;
            lsr.color = new Color(0.04f, 0.02f, 0.05f, 1f);
            lsr.sortingOrder = 5;

            var ninja = WorldSprite("Ninja", world, Root + "/Art/Characters/NinjaGirl/Idle__000.png", 10);
            ninja.transform.position = new Vector3(2.4f, 0f, 0f);
            ninja.transform.localScale = Vector3.one * 1.4f;
            ninja.color = new Color(0.04f, 0.02f, 0.05f, 1f);
            ninja.flipX = true; // menüye doğru baksın
            var anim = ninja.gameObject.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Root + "/Animation/Player/Player.controller");

            // --- Arayüz ---
            Canvas canvas = CreateCanvas("MenuCanvas", 0);
            var shade = NewUi("Shade", canvas.transform);
            shade.anchorMin = new Vector2(0f, 0f);
            shade.anchorMax = new Vector2(0.62f, 1f);
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            var shadeImg = shade.gameObject.AddComponent<Image>();
            shadeImg.sprite = UiSprite("UI_GradientLeft");
            shadeImg.raycastTarget = false;

            RectTransform safe = CreateSafeArea(canvas.transform);

            var mainPanel = NewUi("MainPanel", safe);
            mainPanel.anchorMin = new Vector2(0f, 0f);
            mainPanel.anchorMax = new Vector2(0f, 1f);
            mainPanel.pivot = new Vector2(0f, 0.5f);
            mainPanel.anchoredPosition = new Vector2(120f, 0f);
            mainPanel.sizeDelta = new Vector2(760f, 0f);

            TextMeshProUGUI title = AddText(mainPanel, "Title", "GÖLGE YOLU", 132, FontStyles.Bold, TextAlignmentOptions.Left);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -120f), new Vector2(1000f, 160f));
            title.characterSpacing = 4f;
            title.fontSharedMaterial = TitleMaterial(title.font);

            TextMeshProUGUI subtitle = AddText(mainPanel, "Subtitle", "SHADOW BLADE", 34, FontStyles.Normal, TextAlignmentOptions.Left);
            subtitle.characterSpacing = 42f;
            subtitle.color = new Color(TextColor.r, TextColor.g, TextColor.b, 0.75f);
            Place(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(10f, -290f), new Vector2(900f, 50f));

            Button play = CreateTextButton("Play", mainPanel, "OYNA", Vector2.zero);
            Button settingsBtn = CreateTextButton("Settings", mainPanel, "AYARLAR", Vector2.zero);
            Button quit = CreateTextButton("Quit", mainPanel, "ÇIKIŞ", Vector2.zero);
            float y = -430f;
            foreach (Button b in new[] { play, settingsBtn, quit })
            {
                var rt = (RectTransform)b.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(0f, y);
                y -= 125f;
            }

            TextMeshProUGUI version = AddText(safe, "Version", "v0.1", 26, FontStyles.Normal, TextAlignmentOptions.BottomRight);
            version.color = new Color(1f, 1f, 1f, 0.5f);
            Place(version.rectTransform, new Vector2(1f, 0f), new Vector2(-30f, 24f), new Vector2(200f, 40f));

            SettingsPanel settings = CreateSettingsPanel(safe);
            LevelSelectPanel levelSelect = CreateLevelSelectPanel(safe);

            var menu = canvas.gameObject.AddComponent<MainMenu>();
            var so = new SerializedObject(menu);
            so.FindProperty("levelScene").stringValue = Path.GetFileNameWithoutExtension(LevelScenePath);
            so.FindProperty("mainPanel").objectReferenceValue = mainPanel.gameObject;
            so.FindProperty("settingsPanel").objectReferenceValue = settings;
            so.FindProperty("playButton").objectReferenceValue = play;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("quitButton").objectReferenceValue = quit;
            so.FindProperty("levelSelect").objectReferenceValue = levelSelect;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ================= Yardımcılar =================

        private static void EnsureEventSystem()
        {
            var existing = Object.FindAnyObjectByType<EventSystem>();
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);
            // Eylem atanmamış modül, çalışırken Input System'in varsayılan UI eylemlerini kendisi kullanır.
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static void EnsureFixedAspect(Camera cam)
        {
            if (cam.GetComponent<FixedAspectCamera>() == null)
                cam.gameObject.AddComponent<FixedAspectCamera>();
        }

        private static SpriteRenderer WorldSprite(string name, Transform parent, string spritePath, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingOrder = order;
            return sr;
        }

        private static Canvas CreateCanvas(string name, int sortOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = LayerMask.NameToLayer("UI");
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f; // yatay ekranda boyut yüksekliğe göre ölçeklenir
            return canvas;
        }

        private static RectTransform CreateSafeArea(Transform parent)
        {
            var rt = NewUi("SafeArea", parent);
            Stretch(rt);
            rt.gameObject.AddComponent<SafeAreaFitter>();
            return rt;
        }

        private static RectTransform NewUi(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static TextMeshProUGUI AddText(Transform parent, string name, string text, int size, FontStyles style, TextAlignmentOptions align)
        {
            var rt = NewUi(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = TMP_Settings.defaultFontAsset;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = TextColor;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        /// <summary>Başlık için kırmızı gölgeli (underlay) font materyali; asset olarak saklanır.</summary>
        private static Material TitleMaterial(TMP_FontAsset fontAsset)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(TitleMaterialPath);
            if (mat == null)
            {
                mat = new Material(fontAsset.material);
                AssetDatabase.CreateAsset(mat, TitleMaterialPath);
            }
            mat.shader = fontAsset.material.shader;
            mat.SetTexture(ShaderUtilities.ID_MainTex, fontAsset.atlasTexture);
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(Accent.r, Accent.g, Accent.b, 0.9f));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void AddTitle(RectTransform parent, string text, int size, Vector2 pos)
        {
            TextMeshProUGUI t = AddText(parent, "Title", text, size, FontStyles.Bold, TextAlignmentOptions.Center);
            Place(t.rectTransform, new Vector2(0.5f, 1f), pos, new Vector2(600f, 90f));
        }

        private static RectTransform CreatePanel(string name, Transform parent, Vector2 size)
        {
            var rt = NewUi(name, parent);
            Place(rt, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiSprite("UI_Rounded");
            img.type = Image.Type.Sliced;
            img.color = PanelColor;
            return rt;
        }

        private static ColorBlock ButtonColors()
        {
            var c = ColorBlock.defaultColorBlock;
            // Vurgulu düğme belirgin şekilde açık; diğerleri koyu ve yarı saydam.
            c.normalColor = new Color(0.1f, 0.05f, 0.11f, 0.8f);
            c.highlightedColor = HighlightColor;
            c.selectedColor = HighlightColor;
            c.pressedColor = Accent;
            c.disabledColor = new Color(0.3f, 0.3f, 0.3f, 0.6f);
            c.colorMultiplier = 1f;
            c.fadeDuration = 0.08f;
            return c;
        }

        private static Button CreateTextButton(string name, Transform parent, string label, Vector2 pos)
        {
            var rt = NewUi(name, parent);
            Place(rt, new Vector2(0.5f, 1f), pos, new Vector2(520f, 100f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiSprite("UI_Rounded");
            img.type = Image.Type.Sliced;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.colors = ButtonColors();
            rt.gameObject.AddComponent<UiButtonSound>();

            TextMeshProUGUI t = AddText(rt, "Label", label, 46, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(t.rectTransform);
            return button;
        }

        private static Button CreateIconButton(string name, Transform parent, string icon, float size)
        {
            var rt = NewUi(name, parent);
            rt.sizeDelta = new Vector2(size, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiSprite("UI_TouchButton");
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = ButtonColors();
            colors.normalColor = new Color(1f, 1f, 1f, 0.6f);
            button.colors = colors;
            rt.gameObject.AddComponent<UiButtonSound>();
            AddIcon(rt, icon, 0.5f);
            return button;
        }

        private static void AddIcon(RectTransform parent, string icon, float fraction)
        {
            var irt = NewUi("Icon", parent);
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = parent.sizeDelta * fraction;
            var img = irt.gameObject.AddComponent<Image>();
            img.sprite = UiSprite(icon);
            img.raycastTarget = false;
        }

        private static void CreateTouchButton(string name, Transform parent, string icon, string controlPath,
            Vector2 anchor, Vector2 pos, float size)
        {
            var rt = NewUi(name, parent);
            Place(rt, anchor, pos, new Vector2(size, size));
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiSprite("UI_TouchButton");
            img.color = new Color(1f, 1f, 1f, 0.55f);
            var osb = rt.gameObject.AddComponent<OnScreenButton>();
            var so = new SerializedObject(osb);
            so.FindProperty("m_ControlPath").stringValue = controlPath;
            so.ApplyModifiedPropertiesWithoutUndo();
            AddIcon(rt, icon, 0.5f);
        }

        private static SettingsPanel CreateSettingsPanel(Transform parent)
        {
            RectTransform panel = CreatePanel("SettingsPanel", parent, new Vector2(820f, 560f));
            AddTitle(panel, "AYARLAR", 64, new Vector2(0f, -70f));
            Slider music = CreateSliderRow(panel, "Müzik", -200f);
            Slider sfx = CreateSliderRow(panel, "Efektler", -310f);
            Button back = CreateTextButton("Back", panel, "GERİ", new Vector2(0f, -430f));

            var sp = panel.gameObject.AddComponent<SettingsPanel>();
            var so = new SerializedObject(sp);
            so.FindProperty("musicSlider").objectReferenceValue = music;
            so.FindProperty("sfxSlider").objectReferenceValue = sfx;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);
            return sp;
        }

        private static Slider CreateSliderRow(RectTransform parent, string label, float y)
        {
            TextMeshProUGUI t = AddText(parent, label + "Label", label, 40, FontStyles.Normal, TextAlignmentOptions.Left);
            Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(-235f, y), new Vector2(230f, 60f));

            var root = NewUi(label + "Slider", parent);
            Place(root, new Vector2(0.5f, 1f), new Vector2(110f, y), new Vector2(440f, 44f));
            var slider = root.gameObject.AddComponent<Slider>();

            var bg = NewUi("Background", root);
            Stretch(bg);
            bg.offsetMin = new Vector2(0f, 12f);
            bg.offsetMax = new Vector2(0f, -12f);
            var bgImg = bg.gameObject.AddComponent<Image>();
            bgImg.sprite = UiSprite("UI_Rounded");
            bgImg.type = Image.Type.Sliced;
            bgImg.pixelsPerUnitMultiplier = 4f;
            bgImg.color = new Color(1f, 1f, 1f, 0.15f);

            var fillArea = NewUi("Fill Area", root);
            Stretch(fillArea);
            fillArea.offsetMin = new Vector2(0f, 12f);
            fillArea.offsetMax = new Vector2(0f, -12f);
            var fill = NewUi("Fill", fillArea);
            Stretch(fill);
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.sprite = UiSprite("UI_Rounded");
            fillImg.type = Image.Type.Sliced;
            fillImg.pixelsPerUnitMultiplier = 4f;
            fillImg.color = Accent;

            var handleArea = NewUi("Handle Slide Area", root);
            Stretch(handleArea);
            var handle = NewUi("Handle", handleArea);
            handle.sizeDelta = new Vector2(44f, 0f);
            handle.anchorMin = new Vector2(0f, 0f);
            handle.anchorMax = new Vector2(0f, 1f);
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.sprite = UiSprite("UI_Circle");

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.7f;
            var colors = ButtonColors();
            colors.normalColor = Color.white;
            slider.colors = colors;
            root.gameObject.AddComponent<UiButtonSound>();
            return slider;
        }
    }
}
