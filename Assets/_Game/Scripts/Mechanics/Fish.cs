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

        /// <summary>Hàng đợi của tàu cá từng nhận / sẽ cho cá bay qua (View lấy điểm ô và hình ô).</summary>
        public FishQueue Queue { get; private set; }

        /// <summary>Báo View khi màu đổi trong Inspector (View tự áp material).</summary>
        public event Action ColorChanged;

        /// <summary>Cá rời bàn vào xô; View bay tới xô rồi ẩn.</summary>
        public event Action<Bucket> Taken;

        /// <summary>Cá rời bàn vào ô đợi số `slot`; View ẩn / bay tới ô đó.</summary>
        public event Action<int> Waiting;

        /// <summary>Cá sắp lên xô mà phải bay qua ô đợi `slot` (-1: không có ô, bay thẳng). Phát ngay trước Taken.</summary>
        public event Action<int> Passing;

        /// <summary>Hoàn tác đưa cá về nằm trong ô đợi `slot`; View đặt cá nghỉ ở ô đó, không bay.</summary>
        public event Action<int> Resting;

        /// <summary>Bị chạm mà đàn không ra được (chặn / băng): View lắc mạnh tại chỗ. Không đổi trạng thái.</summary>
        public event Action Blocked;

        /// <summary>Hoàn tác (Load) đưa cá từ ngoài bàn về bàn. GameObject có thể đã bật sẵn (cá nghỉ ở ô đợi) nên View phải tự hiện lại.</summary>
        public event Action Returned;

        public void NotifyBlocked() => Blocked?.Invoke();

        public override void Load(object state)
        {
            bool was = OnBoard;
            base.Load(state);
            if (!was && OnBoard) Returned?.Invoke();
        }

        /// <summary>Cá tự cho phép bị lấy không. Được hỏi khi Board kiểm cá thoát được.</summary>
        public virtual bool CanTake() => true;

        /// <summary>Lấy cá vào xô. Trạng thái đổi ngay; animation do View lo.</summary>
        public void Take(Bucket bucket)
        {
            Leave();
            OnTaken();
            Taken?.Invoke(bucket);
        }

        /// <summary>Đưa cá vào ô đợi `slot` (FishQueue gọi). Trạng thái đổi ngay.</summary>
        public void Wait(FishQueue queue, int slot)
        {
            Queue = queue;
            Leave();
            Waiting?.Invoke(slot);
        }

        /// <summary>FishQueue báo cá sắp được giao thẳng lên xô, bay qua ô `slot` (-1: không). Không đổi trạng thái.</summary>
        public void Pass(FishQueue queue, int slot)
        {
            Queue = queue;
            Passing?.Invoke(slot);
        }

        /// <summary>Hoàn tác (FishQueue.Load): cá đang ở ô đợi `slot` — hiện lại GameObject, View đặt cá nghỉ ở điểm ô.</summary>
        public void Rest(FishQueue queue, int slot)
        {
            Queue = queue;
            gameObject.SetActive(true);
            Resting?.Invoke(slot);
        }

        /// <summary>Gọi ngay sau khi cá rời bàn (lớp con thêm hiệu ứng luật).</summary>
        protected virtual void OnTaken() { }

        private void OnValidate() => ColorChanged?.Invoke();
    }
}
