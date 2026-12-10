using System;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Xô trên tàu nhận cá cùng màu; đầy thì rời tàu. Giỏ (Basket) là lớp con.</summary>
    public class Bucket : MonoBehaviour, IUndoable
    {
        [Tooltip("Màu cá xô nhận. Xô thường do BucketSpawner gán lúc chạy.")]
        [SerializeField] private FishColor _color;

        [Tooltip("Số cá cần để đầy.")]
        [SerializeField, Min(1)] private int _capacity = 10;

        private int _count;

        public FishColor Color => _color;
        public int Capacity => _capacity;
        public int Count => _count;

        /// <summary>Số liệu hiển thị đổi (nhận cá, gán màu, hoàn tác); View cập nhật.</summary>
        public event Action Changed;

        /// <summary>Vừa nhận `n` cá; View nhún, toé nước.</summary>
        public event Action<int> Received;

        /// <summary>Vừa lên tàu từ hàng chờ (không phát khi hoàn tác); View trượt từ cửa vào (BucketEntry) vào chỗ.</summary>
        public event Action Arrived;

        /// <summary>Chỗ trống cho cá màu `color`. Được hỏi khi chạm đàn cá / đổ giỏ.</summary>
        public virtual int SpaceFor(FishColor color) => color == _color ? _capacity - _count : 0;

        /// <summary>Xong việc, rời tàu. Được hỏi cuối mỗi nước.</summary>
        public virtual bool IsDone => _count >= _capacity;

        /// <summary>Rời tàu vì đầy (trừ bộ đếm vật cản). Được hỏi khi IsDone; giỏ hết cá thì không tính.</summary>
        public virtual bool CountsAsFilled => true;

        /// <summary>Số cá xô còn cần (bộ sinh xô tính "đã hứa").</summary>
        public virtual int Demand => _capacity - _count;

        /// <summary>Số cá xô mang theo có thể đổ vào xô khác (bộ sinh xô tính nguồn cung).</summary>
        public virtual int Supply => 0;

        /// <summary>Số cá còn nằm trong (điều kiện thắng tính).</summary>
        public virtual int FishLeft => 0;

        /// <summary>Số trên huy hiệu.</summary>
        public virtual int Badge => _capacity - _count;

        /// <summary>Gọi với từng cá vừa vào xô (trước Receive). Xô mục tiêu giữ lại để đổ ra ô; xô thường bỏ qua.</summary>
        public virtual void Keep(Fish fish) { }

        /// <summary>Gán màu và sức chứa cho xô sinh ra lúc chạy.</summary>
        public void Setup(FishColor color, int capacity)
        {
            _color = color;
            _capacity = capacity;
            _count = 0;
            Changed?.Invoke();
        }

        public void Receive(int n)
        {
            _count += n;
            Received?.Invoke(n);
            Changed?.Invoke();
        }

        /// <summary>Boat gọi khi đưa xô lên tàu từ hàng chờ.</summary>
        public void NotifyArrived() => Arrived?.Invoke();

        protected void RaiseChanged() => Changed?.Invoke();

        /// <summary>Đặt số đã nhận không phát Received (xô mục tiêu đếm sẵn ô đã sáng khi lên tàu).</summary>
        protected void SetCount(int count)
        {
            _count = count;
            Changed?.Invoke();
        }

        public virtual object Save() => new State { Color = _color, Capacity = _capacity, Count = _count };

        public virtual void Load(object state)
        {
            var s = (State)state;
            _color = s.Color;
            _capacity = s.Capacity;
            _count = s.Count;
            Changed?.Invoke();
        }

        private struct State
        {
            public FishColor Color;
            public int Capacity;
            public int Count;
        }
    }
}
