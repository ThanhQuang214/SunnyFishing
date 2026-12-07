using System;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Lớp cha vật cản: bộ đếm giảm 1 mỗi xô đầy, về 0 thì vỡ/tan (rời bàn).</summary>
    public abstract class Obstacle : BoardItem
    {
        [Tooltip("Số xô đầy cần để vỡ/tan. 0 = không vỡ.")]
        [SerializeField, Min(0)] private int _counter = 3;

        private int _count;

        public int Count => _count;

        /// <summary>Bộ đếm đổi (trúng hoặc hoàn tác); View cập nhật số.</summary>
        public event Action Changed;

        /// <summary>Xô đầy trừ 1 mà chưa vỡ; phát trước Changed để View biết lần đổi này cần animation.</summary>
        public event Action Hit;

        /// <summary>Vỡ/tan; phát trước Changed. View chạy hiệu ứng rồi ẩn.</summary>
        public event Action Broken;

        /// <summary>Đúng trong lúc phát Broken do booster phá; View bỏ thời gian chờ khớp lúc xô đầy.</summary>
        public bool BreakingByForce { get; private set; }

        public override bool BlocksPath => true;

        public override bool HasCounter => OnBoard && _count > 0;
        public override int CounterLeft => OnBoard ? _count : 0;

        private void Awake() => _count = _counter;

        /// <summary>Đặt bộ đếm ban đầu (LevelBuilder, trước khi chơi).</summary>
        public void SetCounter(int counter)
        {
            _counter = counter;
            _count = counter;
            Changed?.Invoke();
        }

        public override void OnBucketFilled()
        {
            if (_count <= 0) return;
            _count--;
            if (_count == 0) Break();
            else Hit?.Invoke();
            Changed?.Invoke();
        }

        /// <summary>Phá ngay bất kể bộ đếm (booster Phá vật cản, Chọn cá làm tan băng). Đá cũng phá được.</summary>
        public void ForceBreak()
        {
            if (!OnBoard) return;
            BreakingByForce = true;
            _count = 0;
            Break();
            Changed?.Invoke();
            BreakingByForce = false;
        }

        /// <summary>Gọi khi bộ đếm về 0.</summary>
        protected virtual void Break()
        {
            Leave();
            Broken?.Invoke();
        }

        public override object Save() => new ObstacleState(base.Save(), _count);

        public override void Load(object state)
        {
            var s = (ObstacleState)state;
            base.Load(s.Item);
            _count = s.Count;
            Changed?.Invoke();
        }

        private sealed class ObstacleState
        {
            public readonly object Item;
            public readonly int Count;

            public ObstacleState(object item, int count)
            {
                Item = item;
                Count = count;
            }
        }
    }
}
