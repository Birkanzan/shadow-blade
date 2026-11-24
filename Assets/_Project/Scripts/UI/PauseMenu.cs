using ShadowBlade.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShadowBlade.UI
{
    /// <summary>
    /// Oyun içi duraklatma: Esc / gamepad Start / ekrandaki duraklat düğmesi.
    /// Duraklatınca zaman durur ve oyuncu girişi kapanır; böylece menüde tıklamak
    /// devam edince saldırı ya da zıplama olarak işlenmez.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private string menuScene = "Menu";
        [SerializeField] private PlayerInputReader playerInput;
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private GameObject mainBox;
        [SerializeField] private SettingsPanel settingsPanel;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [Tooltip("Duraklatınca gizlenecek dokunmatik tuşlar.")]
        [SerializeField] private GameObject touchControls;

        public bool IsPaused { get; private set; }

        private void Awake()
        {
            pauseButton.onClick.AddListener(Pause);
            resumeButton.onClick.AddListener(Resume);
            settingsButton.onClick.AddListener(OpenSettings);
            mainMenuButton.onClick.AddListener(GoToMainMenu);
            settingsPanel.Closed += ShowMainBox;
            pauseRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            // Sahne değişirken zaman durmuş kalmasın.
            Time.timeScale = 1f;
            if (settingsPanel != null)
                settingsPanel.Closed -= ShowMainBox;
        }

        private void Update()
        {
            bool toggle = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                          (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
            if (!toggle)
                return;

            if (!IsPaused)
                Pause();
            else if (settingsPanel.gameObject.activeSelf)
                settingsPanel.Close();
            else
                Resume();
        }

        public void Pause()
        {
            if (IsPaused)
                return;
            IsPaused = true;
            Time.timeScale = 0f;
            if (playerInput != null)
                playerInput.enabled = false;
            if (touchControls != null)
                touchControls.SetActive(false);
            pauseButton.gameObject.SetActive(false);
            pauseRoot.SetActive(true);
            settingsPanel.gameObject.SetActive(false);
            ShowMainBox();
        }

        public void Resume()
        {
            if (!IsPaused)
                return;
            IsPaused = false;
            pauseRoot.SetActive(false);
            pauseButton.gameObject.SetActive(true);
            if (touchControls != null)
                touchControls.SetActive(TouchControls.ShouldShow);
            if (playerInput != null)
                playerInput.enabled = true;
            Time.timeScale = 1f;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        private void OpenSettings()
        {
            mainBox.SetActive(false);
            settingsPanel.gameObject.SetActive(true);
        }

        private void ShowMainBox()
        {
            mainBox.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }

        private void GoToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuScene);
        }
    }
}
