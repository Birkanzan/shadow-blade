using System.Collections.Generic;
using UnityEngine;

namespace ShadowBlade.Levels
{
    /// <summary>Oyundaki bölümlerin sıralı listesi.</summary>
    [CreateAssetMenu(menuName = "Shadow Blade/Level Catalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        public List<LevelDefinition> levels = new List<LevelDefinition>();

        public int Count => levels.Count;

        public LevelDefinition Get(int index) =>
            levels.Count == 0 ? null : levels[Mathf.Clamp(index, 0, levels.Count - 1)];
    }
}
