using UnityEngine;

namespace ShadowBlade.Core
{
    /// <summary>
    /// Hangi bölümlerin açıldığını saklar ve oynanacak bölümü sahneler arasında taşır.
    /// Bölüm numaraları 0'dan başlar (ekranda 1'den gösterilir).
    /// </summary>
    public static class GameProgress
    {
        private const string UnlockedKey = "progress.unlockedLevels";
        private const string CurrentKey = "progress.currentLevel";

        /// <summary>Açık bölüm sayısı (en az 1).</summary>
        public static int UnlockedCount => Mathf.Max(1, PlayerPrefs.GetInt(UnlockedKey, 1));

        /// <summary>Oynanacak / oynanan bölüm.</summary>
        public static int CurrentLevel
        {
            get => PlayerPrefs.GetInt(CurrentKey, 0);
            set
            {
                PlayerPrefs.SetInt(CurrentKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static bool IsUnlocked(int level) => level < UnlockedCount;

        /// <summary>Bölüm bitince çağrılır; sonraki bölümün kilidini açar.</summary>
        public static void CompleteLevel(int level, int totalLevels)
        {
            int unlock = Mathf.Min(totalLevels, level + 2);
            if (unlock > UnlockedCount)
                PlayerPrefs.SetInt(UnlockedKey, unlock);
            PlayerPrefs.Save();
        }

        /// <summary>Test için ilerlemeyi sıfırlar.</summary>
        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(UnlockedKey);
            PlayerPrefs.DeleteKey(CurrentKey);
            PlayerPrefs.Save();
        }
    }
}
