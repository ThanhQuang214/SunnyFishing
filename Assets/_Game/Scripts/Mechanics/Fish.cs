using System;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Một chú cá trên lưới. Khung giai đoạn 2A: chỉ có màu; luật lấy cá thêm ở 2B.</summary>
    public class Fish : BoardItem
    {
        [Tooltip("Màu cá; FishView áp material của màu này lên Visual.")]
        [SerializeField] private FishColor _color;

        public FishColor Color => _color;

        /// <summary>Báo View khi màu đổi trong Inspector (View tự áp material).</summary>
        public event Action ColorChanged;

        private void OnValidate() => ColorChanged?.Invoke();
    }
}
