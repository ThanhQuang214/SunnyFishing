using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Một màu cá: mã, tên, màu chốt (GAME_DESIGN mục 4) và material dùng cho Visual.</summary>
    [CreateAssetMenu(menuName = "SunnyFishing/Fish Color", fileName = "FC_New")]
    public class FishColor : ScriptableObject
    {
        [Tooltip("Mã một chữ cái, khớp bảng màu và levels.js (R, O, Y…).")]
        [SerializeField] private string _code;

        [Tooltip("Tên hiển thị tiếng Việt.")]
        [SerializeField] private string _displayName;

        [Tooltip("Màu chốt; không chỉnh tay khác bảng GAME_DESIGN.")]
        [SerializeField] private Color _color = Color.white;

        [Tooltip("Material Variant M_Fish_<Mã> áp lên Visual của cá.")]
        [SerializeField] private Material _material;

        [Tooltip("Prefab cá màu này (PF_Fish_<Mã>); giỏ dùng để thả cá ra biển.")]
        [SerializeField] private Fish _fishPrefab;

        public Fish FishPrefab => _fishPrefab;
        public string Code => _code;
        public string DisplayName => _displayName;
        public Color Color => _color;
        public Material Material => _material;
    }
}
