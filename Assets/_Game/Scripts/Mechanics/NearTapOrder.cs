using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Thứ tự lấy cá khi xô thiếu chỗ (GAME_DESIGN luật 2): gần ô được chạm trước (|dọc| + |ngang|),
    /// hoà → ít lệch ngang (ưu tiên dọc) → gần mép thoát → toạ độ (luôn ra một kết quả).</summary>
    public class NearTapOrder : IComparer<Fish>
    {
        private readonly Vector2Int _tap;
        private readonly Vector2Int _dir;

        public NearTapOrder(Vector2Int tap, Vector2Int dir)
        {
            _tap = tap;
            _dir = dir;
        }

        public int Compare(Fish a, Fish b)
        {
            Vector2Int da = Offset(a.Origin), db = Offset(b.Origin);
            int c = (da.x + da.y).CompareTo(db.x + db.y);
            if (c == 0) c = da.x.CompareTo(db.x);
            if (c == 0) c = Directions.FrontKey(a.Origin, _dir).CompareTo(Directions.FrontKey(b.Origin, _dir));
            if (c == 0) c = a.Origin.y.CompareTo(b.Origin.y);
            return c != 0 ? c : a.Origin.x.CompareTo(b.Origin.x);
        }

        // (|ngang|, |dọc|) so với ô chạm.
        private Vector2Int Offset(Vector2Int cell) =>
            new Vector2Int(Mathf.Abs(cell.x - _tap.x), Mathf.Abs(cell.y - _tap.y));
    }
}
