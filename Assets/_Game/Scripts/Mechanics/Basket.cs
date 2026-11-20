using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Giỏ cá đổ: có sẵn cá, chiếm một chỗ trên tàu tới khi hết cá. Đổ vào xô cùng màu hoặc thả ra biển.</summary>
    public class Basket : Bucket
    {
        [Tooltip("Số cá có sẵn trong giỏ.")]
        [SerializeField, Min(1)] private int _fishCount = 7;

        [Tooltip("Giỏ 'sea': không có xô riêng, phải thả ra biển (hoặc đổ vào xô cùng màu đang có).")]
        [SerializeField] private bool _seaOnly;

        private readonly List<Fish> _pool = new List<Fish>();
        private int _left;

        public bool SeaOnly => _seaOnly;
        public int FishCount => _left;

        public override int SpaceFor(FishColor color) => 0;
        public override bool IsDone => _left <= 0;
        public override bool CountsAsFilled => false;
        public override int Demand => 0;
        public override int Supply => _seaOnly ? 0 : _left;
        public override int FishLeft => _left;
        public override int Badge => _left;

        private void Awake() => _left = _fishCount;

        /// <summary>Đặt số cá trong giỏ (LevelBuilder, trước CreatePool).</summary>
        public void SetFishCount(int count)
        {
            _fishCount = count;
            _left = count;
            RaiseChanged();
        }

        /// <summary>Tạo sẵn cá (ẩn, chưa trên bàn) để thả ra biển hoàn tác được. Gọi trước Board.Init.</summary>
        public void CreatePool(Transform fishParent)
        {
            var prefab = Color != null ? Color.FishPrefab : null;
            if (prefab == null)
            {
                Debug.LogError("Giỏ thiếu FishColor hoặc FishColor thiếu prefab cá.", this);
                return;
            }
            for (int i = 0; i < _fishCount; i++)
            {
                var fish = Instantiate(prefab, fishParent);
                fish.SetOffBoard();
                _pool.Add(fish);
            }
        }

        /// <summary>Bớt `n` cá (đổ vào xô).</summary>
        public void TakeOut(int n)
        {
            _left -= n;
            RaiseChanged();
        }

        /// <summary>Lấy một cá trong giỏ để đặt ra biển.</summary>
        public Fish ReleaseFish()
        {
            var fish = _pool[_fishCount - _left];
            TakeOut(1);
            return fish;
        }

        public override object Save() => new BasketState(base.Save(), _left);

        public override void Load(object state)
        {
            var s = (BasketState)state;
            _left = s.Left;
            base.Load(s.Bucket);
        }

        private sealed class BasketState
        {
            public readonly object Bucket;
            public readonly int Left;

            public BasketState(object bucket, int left)
            {
                Bucket = bucket;
                Left = left;
            }
        }
    }
}
