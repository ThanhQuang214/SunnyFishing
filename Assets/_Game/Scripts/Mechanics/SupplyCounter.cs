using System.Collections.Generic;

namespace SunnyFishing
{
    /// <summary>Đếm cá lấy được (mô phỏng trên bản sao, không đổi trạng thái). Dùng cho bộ sinh xô và gợi ý.</summary>
    public class SupplyCounter
    {
        private readonly Board _board;
        private readonly Current _current;

        public SupplyCounter(Board board, Current current)
        {
            _board = board;
            _current = current;
        }

        /// <summary>Số cá màu `color` lấy ra được nếu chỉ lấy màu đó, không giới hạn xô.</summary>
        public int Availability(FishColor color)
        {
            var removed = new HashSet<BoardItem>();
            while (RemovePass(color, removed)) { }
            return removed.Count;
        }

        /// <summary>Số cá mỗi màu lấy được sau khi dọn tối đa `depth` lớp cá phía trước (mọi màu).</summary>
        public Dictionary<FishColor, int> NearAvailability(int depth)
        {
            var result = new Dictionary<FishColor, int>();
            var removed = new HashSet<BoardItem>();
            for (int d = 0; d <= depth; d++)
            {
                foreach (var f in ExitLayer(removed))
                {
                    removed.Add(f);
                    result.TryGetValue(f.Color, out var n);
                    result[f.Color] = n + 1;
                }
            }
            return result;
        }

        private bool CanExit(Fish f, HashSet<BoardItem> removed) =>
            !removed.Contains(f) && _board.CanExit(f, _current.DirAt(f.Origin), removed);

        private bool RemovePass(FishColor color, HashSet<BoardItem> removed)
        {
            bool changed = false;
            foreach (var f in _board.Fish)
            {
                if (f.Color != color || !CanExit(f, removed)) continue;
                removed.Add(f);
                changed = true;
            }
            return changed;
        }

        private List<Fish> ExitLayer(HashSet<BoardItem> removed)
        {
            var layer = new List<Fish>();
            foreach (var f in _board.Fish)
                if (CanExit(f, removed)) layer.Add(f);
            return layer;
        }
    }
}
