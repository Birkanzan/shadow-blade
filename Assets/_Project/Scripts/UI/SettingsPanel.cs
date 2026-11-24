using System;
using ShadowBlade.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShadowBlade.UI
{
    /// <summary>Müzik ve efekt ses seviyesi ayarları. Kapanınca ayarlar kaydedilir.</summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Button backButton;

        /// <summary>Geri düğmesine basılınca; paneli açan menü kendini geri gösterir.</summary>
        public event Action Closed;

        private void Awake()
        {
            musicSlider.onValueChanged.AddListener(v => GameSettings.MusicVolume = v);
            sfxSlider.onValueChanged.AddListener(v => GameSettings.SfxVolume = v);
            backButton.onClick.AddListener(Close);
        }

        private void OnEnable()
        {
            musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
            sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(musicSlider.gameObject);
        }

        private void OnDisable()
        {
            GameSettings.Save();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            Closed?.Invoke();
        }
    }
}
