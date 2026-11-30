using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Xô mục tiêu (GAME_DESIGN luật 13) ở chỗ đầu tàu màn có ô mục tiêu: nhận cá cùng màu như xô thường
    /// (tối đa = số ô màu đó chưa sáng), giữ cá thật để PourTargetAction đổ ra ô mục tiêu. Mọi ô màu đó sáng → rời tàu
    /// (chỉ hiệu ứng "Đầy!", không trừ vật cản, không tính combo). Số trên xô = số cá còn cần gom.</summary>
    public class TargetBucket : Bucket
    {
        private readonly List<TargetCell> _cells = new List<TargetCell>();
        private readonly List<Fish> _held = new List<Fish>();

        /// <summary>Số ô màu của xô chưa sáng.</summary>
        public int Unlit
        {
            get
            {
                int n = 0;
                foreach (var c in _cells)
                    if (c.Color == Color && !c.Lit) n++;
                return n;
            }
        }

        public bool HasFish => _held.Count > 0;

        public override int SpaceFor(FishColor color) => color == Color ? Mathf.Max(0, Unlit - Count) : 0;

        public override bool IsDone => Unlit == 0;

        public override bool CountsAsFilled => false;

        public override int Demand => Mathf.Max(0, Unlit - Count);

        public override int Badge => Mathf.Max(0, Unlit - Count);

        public override void Keep(Fish fish) => _held.Add(fish);

        /// <summary>Nghe mọi ô mục tiêu của màn (BucketSpawner gọi một lần khi sinh màn): ô sáng → số trên xô đổi.</summary>
        public void Bind(IReadOnlyList<TargetCell> cells)
        {
            foreach (var c in cells)
            {
                _cells.Add(c);
                c.LitUp += RaiseChanged;
            }
        }

        /// <summary>Thành xô rỗng của màu `color`. Sai nếu màu đó đã sáng hết (bỏ qua, sang màu kế).</summary>
        public bool SetupFor(FishColor color)
        {
            int total = 0;
            foreach (var c in _cells)
                if (c.Color == color) total++;
            Setup(color, Mathf.Max(1, total));
            _held.Clear();
            return Unlit > 0;
        }

        /// <summary>Lấy một cá đang giữ ra để thả xuống ô mục tiêu.</summary>
        public Fish Release()
        {
            var fish = _held[_held.Count - 1];
            _held.RemoveAt(_held.Count - 1);
            SetCount(Count - 1);
            return fish;
        }

        public override object Save() => new HeldState(base.Save(), _held.ToArray());

        public override void Load(object state)
        {
            var s = (HeldState)state;
            _held.Clear();
            _held.AddRange(s.Held);
            base.Load(s.Base);
        }

        private readonly struct HeldState
        {
            public readonly object Base;
            public readonly Fish[] Held;

            public HeldState(object b, Fish[] held)
            {
                Base = b;
                Held = held;
            }
        }
    }
}
