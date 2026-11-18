using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Lớp cha của mọi thứ nằm trên lưới (cá, vật cản, vùng). Khung giai đoạn 2A: chỉ có ô chiếm; luật thêm ở 2B.</summary>
    public abstract class BoardItem : MonoBehaviour
    {
        [Tooltip("Các ô chiếm, tính từ ô gốc (vị trí x, z nguyên của GameObject). Trải theo +x, +z.")]
        [SerializeField] private Vector2Int[] _cells = { Vector2Int.zero };

        public Vector2Int[] Cells => _cells;
    }
}
