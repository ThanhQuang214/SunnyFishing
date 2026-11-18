using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Tìm ô nước trống quanh một đàn cá (bán kính 2) để thả cá từ giỏ ra biển.</summary>
    public class SeaPlacement
    {
        public const int Radius = 2;

        private readonly Board _board;
        private readonly Dictionary<Vector2Int, int> _dist = new Dictionary<Vector2Int, int>();
        private readonly Queue<Vector2Int> _queue = new Queue<Vector2Int>();
        private readonly List<Vector2Int> _result = new List<Vector2Int>();
        private int _want;

        public SeaPlacement(Board board) => _board = board;

        /// <summary>Tối đa `want` ô trống gần đàn nhất, theo thứ tự loang (BFS).</summary>
        public List<Vector2Int> FreeCellsNear(List<Fish> school, int want)
        {
            _dist.Clear();
            _queue.Clear();
            _result.Clear();
            _want = want;
            foreach (var f in school)
            {
                _dist[f.Origin] = 0;
                _queue.Enqueue(f.Origin);
            }
            while (_queue.Count > 0 && _result.Count < _want)
                Expand(_queue.Dequeue());
            return new List<Vector2Int>(_result);
        }

        private void Expand(Vector2Int cell)
        {
            int d = _dist[cell];
            if (d >= Radius) return;
            foreach (var step in Directions.Neighbours)
            {
                var n = cell + step;
                if (_result.Count >= _want || _dist.ContainsKey(n)) continue;
                if (!_board.InBounds(n) || !_board.IsFree(n)) continue;
                _dist[n] = d + 1;
                _queue.Enqueue(n);
                _result.Add(n);
            }
        }
    }
}
