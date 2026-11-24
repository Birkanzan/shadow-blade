using System;
using UnityEngine;

namespace ShadowBlade.Core
{
    /// <summary>Oyuncu ayarları (ses seviyeleri). PlayerPrefs'te saklanır.</summary>
    public static class GameSettings
    {
        private const string MusicKey = "settings.musicVolume";
        private const string SfxKey = "settings.sfxVolume";

        /// <summary>Herhangi bir ayar değiştiğinde.</summary>
        public static event Action Changed;

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicKey, 0.7f);
            set
            {
                PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
                Changed?.Invoke();
            }
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxKey, 0.9f);
            set
            {
                PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value));
                Changed?.Invoke();
            }
        }

        /// <summary>Değişiklikleri diske yazar (ayarlar paneli kapanınca çağrılır).</summary>
        public static void Save() => PlayerPrefs.Save();
    }
}
