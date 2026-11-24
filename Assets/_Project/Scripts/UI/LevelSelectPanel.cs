using System;
using ShadowBlade.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShadowBlade.UI
{
    /// <summary>
    /// Ana menüdeki bölüm seçimi. Kilidi açılmamış bölümler soluk ve tıklanamaz.
    /// </summary>
    public sealed class LevelSelectPanel : MonoBehaviour
    {
        [SerializeField] private string gameScene = "SampleScene";
        [SerializeField] private Button[] levelButtons;
        [Tooltip("Her düğmenin üzerindeki kilit simgesi (aynı sırada).")]
        [SerializeField] private GameObject[] lockIcons;
        [SerializeField] private Button backButton;

        public event Action Closed;

        private void Awake()
        {
            for (int i = 0; i < levelButtons.Length; i++)
            {
                int index = i;
                levelButtons[i].onClick.AddListener(() => Play(index));
            }
            backButton.onClick.AddListener(Close);
        }

        private void OnEnable()
        {
            int unlocked = GameProgress.UnlockedCount;
            for (int i = 0; i < levelButtons.Length; i++)
            {
                bool open = i < unlocked;
                levelButtons[i].interactable = open;
                if (lockIcons != null && i < lockIcons.Length && lockIcons[i] != null)
                    lockIcons[i].SetActive(!open);
            }
            // Gamepad için en son açılan bölümü seç.
            int focus = Mathf.Clamp(unlocked - 1, 0, levelButtons.Length - 1);
            if (EventSystem.current != null && levelButtons.Length > 0)
                EventSystem.current.SetSelectedGameObject(levelButtons[focus].gameObject);
        }

        private void Play(int index)
        {
            GameProgress.CurrentLevel = index;
            SceneManager.LoadScene(gameScene);
        }

        public void Close()
        {
            gameObject.SetActive(false);
            Closed?.Invoke();
        }
    }
}
