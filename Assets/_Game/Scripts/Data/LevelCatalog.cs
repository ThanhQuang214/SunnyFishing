using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Danh sách màn (LevelData) theo thứ tự chơi.</summary>
    [CreateAssetMenu(menuName = "SunnyFishing/Level Catalog", fileName = "LevelCatalog")]
    public class LevelCatalog : ScriptableObject
    {
        [Tooltip("LevelData theo thứ tự mở khoá.")]
        [SerializeField] private List<LevelData> _levels = new List<LevelData>();

        public int Count => _levels.Count;

        public LevelData Get(int index) => _levels[index];
    }
}
