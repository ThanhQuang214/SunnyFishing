using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Một bộ bối cảnh: bờ xa phía trên tàu + bờ gần phía dưới khung. Màn chọn bộ qua LevelData.Scenery;
    /// SceneryView đặt mép bờ (pivot của sprite) sát tàu / khung.</summary>
    [CreateAssetMenu(menuName = "SunnyFishing/Scenery Theme", fileName = "SC_New")]
    public class SceneryTheme : ScriptableObject
    {
        [Tooltip("Bờ xa phía trên tàu (T_Scenery_*_Top). Pivot sprite = điểm thấp nhất của mép bờ ở đoạn giữa.")]
        [SerializeField] private Sprite _top;

        [Tooltip("Bờ gần phía dưới khung (T_Scenery_*_Bottom). Pivot sprite = mép bờ cao nhất (y = 1).")]
        [SerializeField] private Sprite _bottom;

        [Tooltip("Màu trải tiếp phía trên mép trên của ảnh bờ trên (màn thấp / máy dài không hở nước). Lấy từ màu chủ đạo ở mép ảnh.")]
        [SerializeField] private Color _topFill = new Color(0.6f, 0.82f, 0.36f);

        [Tooltip("Màu trải tiếp phía dưới mép dưới của ảnh bờ dưới.")]
        [SerializeField] private Color _bottomFill = new Color(0.96f, 0.84f, 0.45f);

        public Sprite Top => _top;
        public Sprite Bottom => _bottom;
        public Color TopFill => _topFill;
        public Color BottomFill => _bottomFill;
    }
}
