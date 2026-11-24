using System.Collections;
using ShadowBlade.Combat;
using ShadowBlade.Enemies.Bosses;
using ShadowBlade.Levels;
using ShadowBlade.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShadowBlade.UI
{
    /// <summary>
    /// Bölüm arayüzü: açılışta bölüm adı, boss can çubuğu, bölüm sonu ekranı.
    /// </summary>
    public sealed class LevelFlowUI : MonoBehaviour
    {
        [SerializeField] private string menuScene = "Menu";

        [Header("Bölüm başlığı")]
        [SerializeField] private CanvasGroup introGroup;
        [SerializeField] private TextMeshProUGUI introNumber;
        [SerializeField] private TextMeshProUGUI introTitle;
        [SerializeField] private TextMeshProUGUI introSubtitle;

        [Header("Boss can çubuğu")]
        [SerializeField] private GameObject bossBar;
        [SerializeField] private TextMeshProUGUI bossName;
        [SerializeField] private Image bossFill;

        [Header("Bölüm sonu")]
        [SerializeField] private GameObject completePanel;
        [SerializeField] private TextMeshProUGUI completeTitle;
        [SerializeField] private TextMeshProUGUI completeSubtitle;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button menuButton;

        [Header("Kapatılacaklar")]
        [SerializeField] private PlayerInputReader playerInput;
        [SerializeField] private PauseMenu pauseMenu;
        [SerializeField] private GameObject touchControls;

        private LevelBuilder builder;
        private TextMeshProUGUI warningText;
        private TextMeshProUGUI enemyCounter;
        private Camera cam;
        private Coroutine warningRoutine;
        private BossBase boss;
        private float shownFill = 1f;

        private void Awake()
        {
            if (introGroup != null)
                introGroup.alpha = 0f;
            if (bossBar != null)
                bossBar.SetActive(false);
            if (completePanel != null)
                completePanel.SetActive(false);
            nextButton.onClick.AddListener(() => builder?.LoadNextLevel());
            menuButton.onClick.AddListener(() =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(menuScene);
            });
        }

        public void Bind(LevelBuilder levelBuilder) => builder = levelBuilder;

        private void Start()
        {
            // Yetenek göstergesi: dokunmatikte tuşların üstünde, masaüstünde sol altta.
            PlayerCombat combat = playerInput != null ? playerInput.GetComponent<PlayerCombat>() : null;
            PlayerTeleport teleport = playerInput != null ? playerInput.GetComponent<PlayerTeleport>() : null;
            SkillChargeIndicator indicator = null;
            if (TouchControls.ShouldShow && touchControls != null)
            {
                indicator = touchControls.GetComponent<SkillChargeIndicator>();
                if (indicator == null)
                    indicator = touchControls.AddComponent<SkillChargeIndicator>();
            }
            else if (!TouchControls.ShouldShow)
                indicator = SkillChargeIndicator.CreateDesktop(transform, introSubtitle != null ? introSubtitle.font : null);
            if (indicator != null)
                indicator.Bind(combat, teleport);
        }

        // ---------- Başlık ----------
        public void ShowIntro(int index, LevelDefinition level)
        {
            if (introGroup == null)
                return;
            introNumber.text = level.IsBossLevel ? $"BÖLÜM {index + 1} · BOSS" : $"BÖLÜM {index + 1}";
            introNumber.color = level.IsBossLevel ? new Color(1f, 0.45f, 0.5f) : new Color(1f, 1f, 1f, 0.8f);
            introTitle.text = Core.TextUtil.ToUpperTr(level.displayName);
            introSubtitle.text = level.subtitle;
            StartCoroutine(IntroRoutine());
        }

        private IEnumerator IntroRoutine()
        {
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                introGroup.alpha = t / 0.5f;
                yield return null;
            }
            introGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(2.2f);
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                introGroup.alpha = 1f - t / 0.8f;
                yield return null;
            }
            introGroup.alpha = 0f;
        }

        // ---------- Uyarı ----------
        /// <summary>Ekranın üst ortasında kısa süreli uyarı yazısı gösterir.</summary>
        public void ShowWarning(string message)
        {
            if (warningText == null)
            {
                var go = new GameObject("Warning", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = new Vector2(0.1f, 0.68f);
                rt.anchorMax = new Vector2(0.9f, 0.8f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                warningText = go.AddComponent<TextMeshProUGUI>();
                if (introSubtitle != null)
                    warningText.font = introSubtitle.font;
                warningText.alignment = TextAlignmentOptions.Center;
                warningText.fontSize = 46f;
                warningText.enableAutoSizing = true;
                warningText.fontSizeMin = 24f;
                warningText.fontSizeMax = 46f;
                warningText.raycastTarget = false;
                warningText.color = new Color(1f, 0.45f, 0.4f);
            }
            warningText.text = message;
            if (warningRoutine != null)
                StopCoroutine(warningRoutine);
            warningRoutine = StartCoroutine(WarningRoutine());
        }

        private IEnumerator WarningRoutine()
        {
            warningText.gameObject.SetActive(true);
            Color c = warningText.color;
            c.a = 1f;
            warningText.color = c;
            yield return new WaitForSeconds(1.6f);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                c.a = 1f - t / 0.5f;
                warningText.color = c;
                yield return null;
            }
            warningText.gameObject.SetActive(false);
        }

        // ---------- Boss ----------
        public void TrackBoss(BossBase target)
        {
            boss = target;
            bossName.text = Core.TextUtil.ToUpperTr(boss.DisplayName);
            boss.Activated += () => bossBar.SetActive(true);
            boss.Defeated += () => StartCoroutine(HideBossBar());
        }

        // ---------- Düşman sayacı ----------
        private TextMeshProUGUI CreateText(string name, Vector2 anchorMin, Vector2 anchorMax, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var text = go.AddComponent<TextMeshProUGUI>();
            if (introSubtitle != null)
                text.font = introSubtitle.font;
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = size * 0.5f;
            text.fontSizeMax = size;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>Üst ortada kalan düşman sayısı; en yakın düşman ekran dışındaysa yönünü gösterir.</summary>
        private void UpdateEnemyCounter()
        {
            if (builder == null || builder.Current == null || builder.Current.IsBossLevel ||
                (completePanel != null && completePanel.activeSelf))
            {
                if (enemyCounter != null)
                    enemyCounter.gameObject.SetActive(false);
                return;
            }
            if (enemyCounter == null)
                enemyCounter = CreateText("EnemyCounter", new Vector2(0.3f, 0.86f), new Vector2(0.7f, 0.95f), 38f);
            enemyCounter.gameObject.SetActive(true);
            if (cam == null)
                cam = Camera.main;

            int alive = builder.AliveEnemies;
            if (alive == 0)
            {
                enemyCounter.text = "YOL AÇIK  >>";
                enemyCounter.color = new Color(0.55f, 1f, 0.6f);
                return;
            }

            string arrowL = "", arrowR = "";
            Vector2 from = playerInput != null ? (Vector2)playerInput.transform.position : Vector2.zero;
            if (cam != null && builder.TryGetNearestEnemy(from, out Vector2 enemy))
            {
                Vector3 vp = cam.WorldToViewportPoint(enemy);
                if (vp.x < 0f)
                    arrowL = "<<  ";
                else if (vp.x > 1f)
                    arrowR = "  >>";
            }
            enemyCounter.text = $"{arrowL}DÜŞMAN: {alive}{arrowR}";
            enemyCounter.color = new Color(1f, 0.85f, 0.75f);
        }

        private void Update()
        {
            UpdateEnemyCounter();
            if (boss == null || bossFill == null || !bossBar.activeSelf)
                return;
            Health h = boss.Health;
            float target = h.Max > 0 ? (float)h.Current / h.Max : 0f;
            shownFill = Mathf.MoveTowards(shownFill, target, Time.unscaledDeltaTime * 1.5f);
            bossFill.fillAmount = shownFill;
        }

        private IEnumerator HideBossBar()
        {
            yield return new WaitForSeconds(1.2f);
            bossBar.SetActive(false);
        }

        // ---------- Bölüm sonu ----------
        public void ShowComplete(bool lastLevel, bool bossLevel)
        {
            if (playerInput != null)
                playerInput.enabled = false;
            if (pauseMenu != null)
                pauseMenu.enabled = false;
            if (touchControls != null)
                touchControls.SetActive(false);

            completeTitle.text = lastLevel ? "ZAFER!" : bossLevel ? "BOSS YENİLDİ" : "BÖLÜM TAMAMLANDI";
            completeSubtitle.text = lastLevel
                ? "Gölge Yolu'nun sonuna ulaştın."
                : bossLevel ? "Yeni bölümler daha zorlu olacak." : "Yol devam ediyor...";
            nextButton.gameObject.SetActive(!lastLevel);
            completePanel.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(lastLevel ? menuButton.gameObject : nextButton.gameObject);
        }
    }
}
