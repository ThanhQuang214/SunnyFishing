using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Danh sách prefab màn theo thứ tự chơi.</summary>
    [CreateAssetMenu(menuName = "SunnyFishing/Level Catalog", fileName = "LevelCatalog")]
    public class LevelCatalog : ScriptableObject
    {
        [Tooltip("Prefab màn (variant của LV_Base), theo thứ tự mở khoá.")]
        [SerializeField] private List<GameObject> _levels = new List<GameObject>();

        public int Count => _levels.Count;

        public GameObject Get(int index) => _levels[index];
    }
}
