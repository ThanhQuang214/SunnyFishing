using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Mục tiêu của booster Bánh lái (GAME_DESIGN luật 10): một trong hai mũi tên chọn chiều xoay hiện trên nút Bánh lái.
    /// Nút mũi tên gửi chính component này làm "vật được chạm" qua BoosterBarView.UseOption.</summary>
    public class HelmTurn : MonoBehaviour
    {
        [Tooltip("Xoay theo chiều kim đồng hồ; tắt = ngược chiều kim đồng hồ.")]
        [SerializeField] private bool _clockwise = true;

        public bool Clockwise => _clockwise;
    }
}
