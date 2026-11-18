using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Lớp cha vật cản (thùng, đá, băng). Khung giai đoạn 2A: chỉ có bộ đếm; luật vỡ/tan thêm ở 2B.</summary>
    public abstract class Obstacle : BoardItem
    {
        [Tooltip("Số xô đầy cần để vỡ/tan. 0 = không vỡ (đá).")]
        [SerializeField, Min(0)] private int _counter = 3;

        public int Counter => _counter;
    }
}
