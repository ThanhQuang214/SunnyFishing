using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Giỏ cá đổ (có sẵn cá) chiếm một chỗ trên tàu. Khung giai đoạn 2A; luật đổ thêm ở 2B.</summary>
    public class Basket : Bucket
    {
        [Tooltip("Số cá có sẵn trong giỏ.")]
        [SerializeField, Min(1)] private int _fishCount = 7;

        [Tooltip("Giỏ 'sea': không có xô riêng, phải thả ra biển (hoặc đổ vào xô cùng màu đang có).")]
        [SerializeField] private bool _seaOnly;

        public int FishCount => _fishCount;
        public bool SeaOnly => _seaOnly;
    }
}
