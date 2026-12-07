using System;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Một chú cá trên lưới. Được lấy khi thoát được theo hải lưu và có chỗ trong xô cùng màu.</summary>
    public class Fish : BoardItem
    {
        [Tooltip("Màu cá; FishView áp material của màu này lên Visual.")]
        [SerializeField] private FishColor _color;

        public FishColor Color => _color;

        /// <summary>Báo View khi màu đổi trong Inspector (View tự áp material).</summary>
        public event Action ColorChanged;

        /// <summary>Cá rời bàn vào xô; View bay tới xô rồi ẩn.</summary>
        public event Action<Bucket> Taken;

        /// <summary>Bị chạm mà đàn không ra được (chặn / băng): View lắc mạnh tại chỗ. Không đổi trạng thái.</summary>
        public event Action Blocked;

        public void NotifyBlocked() => Blocked?.Invoke();

        /// <summary>Cá tự cho phép bị lấy không. Được hỏi khi Board kiểm cá thoát được.</summary>
        public virtual bool CanTake() => true;

        /// <summary>Lấy cá vào xô. Trạng thái đổi ngay; animation do View lo.</summary>
        public void Take(Bucket bucket)
        {
            Leave();
            OnTaken();
            Taken?.Invoke(bucket);
        }

        /// <summary>Gọi ngay sau khi cá rời bàn (lớp con thêm hiệu ứng luật).</summary>
        protected virtual void OnTaken() { }

        private void OnValidate() => ColorChanged?.Invoke();
    }
}
