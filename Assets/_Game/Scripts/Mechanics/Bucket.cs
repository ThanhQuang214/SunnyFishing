using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Xô trên tàu nhận cá cùng màu. Khung giai đoạn 2A: chỉ có số liệu; luật thêm ở 2B.</summary>
    public class Bucket : MonoBehaviour
    {
        [Tooltip("Màu cá xô nhận. Xô thường do BucketSpawner gán lúc chạy.")]
        [SerializeField] private FishColor _color;

        [Tooltip("Số cá cần để đầy.")]
        [SerializeField, Min(1)] private int _capacity = 10;

        public FishColor Color => _color;
        public int Capacity => _capacity;
    }
}
