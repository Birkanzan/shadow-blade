using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShadowBlade.UI
{
    /// <summary>Ana menü: Oyna, Ayarlar, Çıkış.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        [SerializeField] private string levelScene = "SampleScene";
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private SettingsPanel settingsPanel;
        [SerializeField] private LevelSelectPanel levelSelect;
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        private void Awake()
        {
            Time.timeScale = 1f;
            playButton.onClick.AddListener(Play);
            settingsButton.onClick.AddListener(OpenSettings);
            quitButton.onClick.AddListener(Quit);
            settingsPanel.Closed += ShowMain;
            if (levelSelect != null)
                levelSelect.Closed += ShowMain;
            // Web sürümünde çıkış anlamsız.
            if (Application.platform == RuntimePlatform.WebGLPlayer)
                quitButton.gameObject.SetActive(false);
        }

        private void Start()
        {
            settingsPanel.gameObject.SetActive(false);
            if (levelSelect != null)
                levelSelect.gameObject.SetActive(false);
            ShowMain();
        }

        private void OnDestroy()
        {
            if (settingsPanel != null)
                settingsPanel.Closed -= ShowMain;
            if (levelSelect != null)
                levelSelect.Closed -= ShowMain;
        }

        private void Play()
        {
            // Bölüm seçimi varsa onu aç; yoksa doğrudan oyuna gir.
            if (levelSelect != null)
            {
                mainPanel.SetActive(false);
                levelSelect.gameObject.SetActive(true);
                return;
            }
            playButton.interactable = false;
            SceneManager.LoadScene(levelScene);
        }

        private void OpenSettings()
        {
            mainPanel.SetActive(false);
            settingsPanel.gameObject.SetActive(true);
        }

        private void ShowMain()
        {
            mainPanel.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }
    }
}
