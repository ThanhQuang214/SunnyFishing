using UnityEngine;

namespace SunnyFishing
{
    /// <summary>
    /// Đường bơi của một cá tới mép trong khung (FishView dùng khi cá bị lấy): thẳng theo hải lưu, lệch ngang theo sóng
    /// đặt theo vị trí dọc hướng bơi — cá cùng hàng đi trên cùng một "đường ray" sóng nên cả đàn uốn thành một dải.
    /// Đi qua ô còn vật (cá khác, thùng, đá, băng) thì chìm xuống, ra khỏi thì trồi lên.
    /// </summary>
    public class FishSwim
    {
        // Cá dừng trước thanh khung một chút để không đè lên thanh.
        private const float EdgeGap = 0.35f;

        private readonly Transform _root;
        private readonly Transform _visual;
        private readonly Board _board;
        private readonly FrameBuilder _frame;
        private readonly GameConfig _config;
        private Vector3 _from;
        private Vector3 _step;
        private Vector3 _side;
        private float _start;
        private float _length;
        private float _sink;
        private bool _under;

        /// <summary>Thời gian bơi của lần Begin gần nhất (giây).</summary>
        public float Duration { get; private set; }

        public FishSwim(Transform root, Transform visual, Board board, GameConfig config)
        {
            _root = root;
            _visual = visual;
            _board = board;
            _frame = board.GetComponentInChildren<FrameBuilder>(true);
            _config = config;
        }

        /// <summary>Tính đường từ ô origin theo hướng dir tới mép khung.</summary>
        public void Begin(Vector2Int origin, Vector2Int dir)
        {
            _from = _root.position;
            _step = _board.WorldOf(origin + dir) - _board.WorldOf(origin);
            _side = Vector3.Cross(Vector3.up, _step);
            _start = Vector2.Dot(origin, dir);
            _length = Mathf.Max(0.5f, EdgeDistance(origin, dir) - EdgeGap);
            Duration = Mathf.Min(_length / Mathf.Max(_config.SwimSpeed, 0.1f), _config.SwimTime);
            _sink = 0f;
            _under = false;
        }

        /// <summary>Đặt cá ở tiến độ t (0→1). Trả về true khi cá vừa chìm hoặc vừa trồi (FishView phát gợn).</summary>
        public bool Step(float t, Vector3 visualPos)
        {
            float s = t * _length;
            var before = _root.position;
            _root.position = _from + _step * s + _side * Lateral(s);
            var moved = _root.position - before;
            if (moved.sqrMagnitude > 1e-8f) _visual.rotation = Quaternion.LookRotation(moved);
            return Sink(visualPos);
        }

        // Sóng theo toạ độ dọc hướng bơi (không theo thời gian) → cá hàng sau đi đúng đường cá hàng trước; vào/ra êm trong 1 ô.
        private float Lateral(float s)
        {
            float env = Mathf.Clamp01(s) * Mathf.Clamp01(_length - s);
            float phase = (_start + s) / Mathf.Max(_config.SwimWaveLength, 0.1f);
            return _config.SwimWaveAmplitude * env * Mathf.Sin(phase * 2f * Mathf.PI);
        }

        private bool Sink(Vector3 visualPos)
        {
            var cell = _board.CellOf(_root.position);
            bool under = !_board.IsFree(cell);
            float depth = _config.SwimSinkDepth;
            float rate = depth / Mathf.Max(_config.SwimSinkTime, 1e-3f);
            _sink = Mathf.MoveTowards(_sink, under ? depth : 0f, rate * Time.deltaTime);
            _visual.localPosition = visualPos + Vector3.down * _sink;
            if (under == _under) return false;
            _under = under;
            return true;
        }

        // Số ô từ tâm ô origin tới mép trong khung theo hướng dir (toạ độ LV_Base = toạ độ ô).
        private float EdgeDistance(Vector2Int origin, Vector2Int dir)
        {
            if (_frame == null || !_frame.IsBuilt) return 1f;
            var r = _frame.Area;
            if (dir.x > 0) return r.xMax - origin.x;
            if (dir.x < 0) return origin.x - r.xMin;
            return dir.y > 0 ? r.yMax - origin.y : origin.y - r.yMin;
        }
    }
}
