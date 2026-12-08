using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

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

        [Tooltip("Cửa vào cạnh đuôi tàu (BucketEntry): xô mới trượt từ đây lên tàu.")]
        [FormerlySerializedAs("_rampPoint")]
        [SerializeField] private Transform _entryPoint;

        [Tooltip("Prefab hình xô rời tàu (PF_BucketGhost).")]
        [SerializeField] private BucketGhostView _ghostPrefab;

        [Tooltip("Chờ cá tối đa thêm (giây) sau thời gian bay dự kiến — phòng cá bị huỷ giữa đường.")]
        [SerializeField, Min(0f)] private float _catchTimeout = 0.6f;

        private readonly List<BucketGhostView> _ghosts = new List<BucketGhostView>();
        private int _seq;
        private Boat _boat;
        private ComboCounter _combo;

        public Transform EntryPoint => _entryPoint;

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

        /// <summary>Hình `ghost` là hình cũ nhất còn diễn ở chỗ của nó (xô sau ở cùng chỗ đợi hình trước POP mới hiện).</summary>
        public bool IsFront(BucketGhostView ghost)
        {
            foreach (var g in _ghosts)
                if (g != ghost && g.Busy && g.transform.parent == ghost.transform.parent && g.Seq < ghost.Seq) return false;
            return true;
        }

        /// <summary>Cá bay tới xô `view` lượt `session` đã rời tàu: được rơi vào khi hình của nó đứng đầu hàng (hoặc không còn hình).</summary>
        public bool CanCatchDeparted(BucketView view, int session)
        {
            foreach (var g in _ghosts)
                if (g.Busy && g.Owner == view && g.Session == session) return IsFront(g);
            return true;
        }

        private void OnDeparted(int slot, Bucket bucket)
        {
            if (_config == null || _config.InstantMode || _ghostPrefab == null || !isActiveAndEnabled) return;
            var view = bucket.GetComponent<BucketView>();
            int pending = view != null ? view.Pending : 0;
            float timeout = _config.FishArriveTime + _catchTimeout;
            var visit = new BucketGhostView.Visit(bucket, view, pending, _combo != null ? _combo.Level : 0);
            var ghost = FreeGhost();
            ghost.Join(this, ++_seq);
            ghost.Play(visit, bucket.transform.parent, timeout, _config.BucketFullTime);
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
