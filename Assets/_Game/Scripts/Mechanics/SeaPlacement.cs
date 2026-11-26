using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Tìm ô nước trống quanh một đàn cá (bán kính 2) để thả cá từ giỏ ra biển (GAME_DESIGN luật 4, 13):
    /// ô ưu tiên (ô mục tiêu cùng màu chưa sáng) trước, rồi ô thường gần nhất; ô cấm (ô mục tiêu khác màu) bỏ qua.</summary>
    public class SeaPlacement
    {
        public const int Radius = 2;

        private readonly Board _board;
        private readonly Dictionary<Vector2Int, int> _dist = new Dictionary<Vector2Int, int>();
        private readonly Queue<Vector2Int> _queue = new Queue<Vector2Int>();
        private readonly List<Vector2Int> _found = new List<Vector2Int>();
        private readonly List<Vector2Int> _result = new List<Vector2Int>();

        public SeaPlacement(Board board) => _board = board;

        /// <summary>Số ô ưu tiên trong lần tìm gần nhất (thả ra biển làm sáng bấy nhiêu ô mục tiêu).</summary>
        public int PreferredCount { get; private set; }

        /// <summary>Tối đa `want` ô thả được cho cá màu `color`: ô ưu tiên trước, rồi theo thứ tự loang (BFS).</summary>
        public List<Vector2Int> FreeCellsNear(List<Fish> school, int want, FishColor color)
        {
            _dist.Clear();
            _queue.Clear();
            _found.Clear();
            foreach (var f in school)
            {
                _dist[f.Origin] = 0;
                _queue.Enqueue(f.Origin);
            }
            while (_queue.Count > 0) Expand(_queue.Dequeue());
            return Pick(want, color);
        }

        // Loang qua mọi ô không bị chặn (kể cả ô cấm thả) trong bán kính.
        private void Expand(Vector2Int cell)
        {
            int d = _dist[cell];
            if (d >= Radius) return;
            foreach (var step in Directions.Neighbours)
            {
                var n = cell + step;
                if (_dist.ContainsKey(n) || !_board.InBounds(n) || !_board.IsFree(n)) continue;
                _dist[n] = d + 1;
                _queue.Enqueue(n);
                _found.Add(n);
            }
        }

        private List<Vector2Int> Pick(int want, FishColor color)
        {
            _result.Clear();
            AddRank(1, want, color);
            PreferredCount = _result.Count;
            AddRank(0, want, color);
            return new List<Vector2Int>(_result);
        }

        private void AddRank(int rank, int want, FishColor color)
        {
            foreach (var c in _found)
                if (_result.Count < want && _board.DropRank(c, color) == rank) _result.Add(c);
        }
    }
}
