using System;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hải lưu: hướng thoát chung, đếm lượt và xoay theo chiều kim đồng hồ (Bánh lái xoay được cả hai chiều).</summary>
    public class Current : MonoBehaviour, IUndoable
    {
        [Tooltip("Hướng thoát lúc mở màn.")]
        [SerializeField] private ExitDirection _direction = ExitDirection.Left;

        [Tooltip("Số lượt rồi xoay một lần. 0 = không xoay.")]
        [SerializeField, Min(0)] private int _turnsPerRotation;

        private ExitDirection _dir;
        private int _turnsLeft;
        private bool _earlyUsed;

        public ExitDirection Direction => _dir;
        public int TurnsLeft => _turnsLeft;
        public bool Rotates => _turnsPerRotation > 0;
        /// <summary>Xoay sau mỗi nước (GAME_DESIGN luật 5): đổi hướng là nhịp chơi → không banner; chip lượt màu thường.</summary>
        public bool EveryTurn => _turnsPerRotation == 1;

        /// <summary>Hướng vừa đổi (xoay hoặc hoàn tác); View quay cá, cập nhật mũi tên.</summary>
        public event Action Rotated;

        /// <summary>Đặt hướng và nhịp xoay từ LevelData (trước Init).</summary>
        public void Configure(ExitDirection direction, int turnsPerRotation)
        {
            _direction = direction;
            _turnsPerRotation = turnsPerRotation;
        }

        public void Init()
        {
            _dir = _direction;
            _turnsLeft = _turnsPerRotation;
            _earlyUsed = false;
            Rotated?.Invoke();
        }

        /// <summary>Hướng thoát tại một ô (vùng xoáy sẽ đổi hướng cục bộ sau).</summary>
        public Vector2Int DirAt(Vector2Int cell) => Directions.ToVector(_dir);

        /// <summary>Gọi cuối mỗi nước đi.</summary>
        public void EndTurn()
        {
            if (!Rotates) return;
            _turnsLeft--;
            if (_turnsLeft <= 0) Rotate();
        }

        /// <summary>Lưới an toàn: kẹt khi còn ≤ 2 lượt nữa mới xoay → xoay luôn (1 lần mỗi màn).</summary>
        public bool TryRotateEarly()
        {
            if (!Rotates || _earlyUsed || _turnsLeft > 2) return false;
            _earlyUsed = true;
            Rotate();
            return true;
        }

        /// <summary>Lần đổi hướng gần nhất theo chiều kim đồng hồ (xoay theo lượt luôn đúng; Bánh lái tuỳ chọn). Banner quay bánh lái theo chiều này.</summary>
        public bool LastClockwise { get; private set; } = true;

        /// <summary>Booster Bánh lái: xoay một nấc ngay theo chiều đã chọn, giữ nguyên bộ đếm lượt xoay.</summary>
        public void RotateNow(bool clockwise)
        {
            _dir = clockwise ? Directions.Next(_dir) : Directions.Prev(_dir);
            LastClockwise = clockwise;
            Rotated?.Invoke();
        }

        private void Rotate()
        {
            _dir = Directions.Next(_dir);
            LastClockwise = true;
            _turnsLeft = _turnsPerRotation;
            Rotated?.Invoke();
        }

        public object Save() => new State { Dir = _dir, TurnsLeft = _turnsLeft, EarlyUsed = _earlyUsed };

        public void Load(object state)
        {
            var s = (State)state;
            _dir = s.Dir;
            _turnsLeft = s.TurnsLeft;
            _earlyUsed = s.EarlyUsed;
            Rotated?.Invoke();
        }

        private struct State
        {
            public ExitDirection Dir;
            public int TurnsLeft;
            public bool EarlyUsed;
        }
    }
}
