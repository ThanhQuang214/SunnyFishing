using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hướng thoát, theo chiều kim đồng hồ trên màn hình (lên = +z).</summary>
    public enum ExitDirection { Left, Up, Right, Down }

    public static class Directions
    {
        public static readonly Vector2Int[] Neighbours =
            { Vector2Int.left, Vector2Int.up, Vector2Int.right, Vector2Int.down };

        public static Vector2Int ToVector(ExitDirection d) => Neighbours[(int)d];

        public static ExitDirection Next(ExitDirection d) => (ExitDirection)(((int)d + 1) % 4);

        /// <summary>Một nấc ngược chiều kim đồng hồ (Bánh lái chọn chiều ngược).</summary>
        public static ExitDirection Prev(ExitDirection d) => (ExitDirection)(((int)d + 3) % 4);

        /// <summary>Khoá sắp xếp "lớp ngoài trước": ô gần mép thoát nhất có khoá nhỏ nhất.</summary>
        public static int FrontKey(Vector2Int cell, Vector2Int dir) => -(cell.x * dir.x + cell.y * dir.y);
    }
}
