using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Trên PF_Boat: xô/giỏ rời tàu (Boat.Departed) → một hình xô (BucketGhostView, lấy từ kho dùng lại) đứng tại chỗ
    /// nguyên cỡ tới khi mọi cá đang bay tới đã rơi vào (BucketView chuyển từng cá qua CatchDeparted), rồi "Đầy!", xoay một
    /// vòng và POP — trong khi luật đã cất xô ngay. Chỗ còn hình đang diễn thì xô mới (BucketView) đợi (IsSlotBusy).
    /// Hoàn tác (Boat.Restored) → cất hết hình.</summary>
    [RequireComponent(typeof(Boat))]
    public class BoatBucketsView : MonoBehaviour
    {
        [Tooltip("Thời gian cá bay, xô đầy. Bật InstantMode → không diễn.")]
        [SerializeField] private GameConfig _config;

        [Tooltip("Chỗ chờ đầu trên Ramp (QueueSlot_0): xô mới trượt từ đây lên tàu.")]
        [SerializeField] private Transform _rampPoint;

        [Tooltip("Prefab hình xô rời tàu (PF_BucketGhost).")]
        [SerializeField] private BucketGhostView _ghostPrefab;

        [Tooltip("Chờ cá tối đa thêm (giây) sau thời gian bay dự kiến — phòng cá bị huỷ giữa đường.")]
        [SerializeField, Min(0f)] private float _catchTimeout = 0.6f;

        private readonly List<BucketGhostView> _ghosts = new List<BucketGhostView>();
        private Boat _boat;
        private ComboCounter _combo;

        public Transform RampPoint => _rampPoint;

        private void Awake()
        {
            _boat = GetComponent<Boat>();
            _combo = GetComponent<ComboCounter>();
            _boat.Departed += OnDeparted;
            _boat.Restored += OnRestored;
        }

        private void OnDestroy()
        {
            if (_boat == null) return;
            _boat.Departed -= OnDeparted;
            _boat.Restored -= OnRestored;
        }

        /// <summary>Còn hình xô đầy đang diễn ở bất kỳ chỗ nào — QueueView đợi hết rồi mới đổi hàng chờ (khớp lúc xô mới bay lên).</summary>
        public bool AnySlotBusy
        {
            get
            {
                foreach (var g in _ghosts)
                    if (g.Busy) return true;
                return false;
            }
        }

        /// <summary>Chỗ `slot` còn hình xô đầy đang diễn (xô mới chưa được vào).</summary>
        public bool IsSlotBusy(Transform slot)
        {
            foreach (var g in _ghosts)
                if (g.Busy && g.transform.parent == slot) return true;
            return false;
        }

        /// <summary>Một cá vừa rơi vào xô `view` ở lượt `session` — lượt đó đã rời tàu, chuyển cho hình của nó.</summary>
        public void CatchDeparted(BucketView view, int session)
        {
            foreach (var g in _ghosts)
                if (g.Busy && g.Owner == view && g.Session == session) g.Catch();
        }

        private void OnDeparted(int slot, Bucket bucket)
        {
            if (_config == null || _config.InstantMode || _ghostPrefab == null || !isActiveAndEnabled) return;
            var view = bucket.GetComponent<BucketView>();
            int pending = view != null ? view.Pending : 0;
            float timeout = _config.FishArriveTime + _catchTimeout;
            var visit = new BucketGhostView.Visit(bucket, view, pending, _combo != null ? _combo.Level : 0);
            FreeGhost().Play(visit, bucket.transform.parent, timeout, _config.BucketFullTime);
        }

        private void OnRestored()
        {
            foreach (var g in _ghosts) g.Stop();
        }

        // Hình đã diễn xong (ẩn) được dùng lại; không Destroy trong màn.
        private BucketGhostView FreeGhost()
        {
            foreach (var g in _ghosts)
                if (!g.gameObject.activeSelf) return g;
            var created = Instantiate(_ghostPrefab, transform);
            created.gameObject.SetActive(false);
            _ghosts.Add(created);
            return created;
        }
    }
}
