using System.Collections;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Đường bay của cá qua ô đợi (GAME_DESIGN luật 16), điều khiển FishView bằng các bước nhỏ:
    /// vào ô (bơi → lặn → bay tới điểm ô → rơi → nghỉ, hình ẩn); rời ô lên xô khi có xô cùng màu; bay qua ô lên xô
    /// khi được giao thẳng. Hoàn tác đưa cá về ô (Fish.Resting) → đặt cá nghỉ ngay, không bay. Chỉ hiển thị.</summary>
    [RequireComponent(typeof(FishView))]
    public class FishSlotView : MonoBehaviour
    {
        private enum Phase { None, ToSlot, Resting }

        [Tooltip("Thời gian chặng vào ô và chặng ô → xô. Bật InstantMode → cá nghỉ ngay, không bay.")]
        [SerializeField] private GameConfig _config;

        private Fish _fish;
        private FishView _view;
        private FishQueueView _slots;
        private Phase _phase;
        private int _slot = -1;
        private int _pass = -1;
        private bool _expected;
        private Bucket _next;
        private bool _held;
        private bool _landed;
        private BucketView _waitFor;

        private Vector3 PointPos
        {
            get
            {
                var point = _fish.Queue != null ? _fish.Queue.PointOf(_slot) : null;
                return point != null ? point.position : transform.position;
            }
        }

        private void Awake()
        {
            _fish = GetComponent<Fish>();
            _view = GetComponent<FishView>();
            _fish.Waiting += OnWaiting;
            _fish.Passing += OnPassing;
            _fish.Resting += OnResting;
        }

        private void OnDestroy()
        {
            if (_fish == null) return;
            _fish.Waiting -= OnWaiting;
            _fish.Passing -= OnPassing;
            _fish.Resting -= OnResting;
        }

        // Ẩn (hoàn tác, đổi màn) → bỏ trạng thái; Rest bật lại rồi đặt lại.
        private void OnDisable() => Clear();

        private void Clear()
        {
            StopWaiting();
            Release();
            _phase = Phase.None;
            _pass = -1;
            _next = null;
            _expected = false;
        }

        private void Bind(int slot)
        {
            _slot = slot;
            _slots = _fish.Queue != null ? _fish.Queue.GetComponentInChildren<FishQueueView>(true) : null;
        }

        private void OnWaiting(int slot)
        {
            Bind(slot);
            _phase = Phase.ToSlot;
            if (_config == null || !_view.Animated) { Rest(); return; }
            _view.Run(ToSlot());
        }

        private void OnPassing(int slot)
        {
            Bind(slot);
            _pass = slot;
        }

        private void OnResting(int slot)
        {
            Bind(slot);
            Rest();
        }

        private void Rest()
        {
            _phase = Phase.Resting;
            _view.Park(PointPos);
        }

        /// <summary>FishView.OnTaken hỏi: cá này đang đi qua ô đợi? True = FishSlotView đã nhận lo đường bay tới xô.</summary>
        public bool TryTake(Bucket bucket)
        {
            var phase = _phase;
            int via = _pass;
            _pass = -1;
            if (phase == Phase.ToSlot) { _next = bucket; _view.Expect(bucket); Hold(); return true; }
            if (phase != Phase.Resting && via < 0) return false;
            _phase = Phase.None;
            _view.Expect(bucket);
            if (phase == Phase.Resting && !InPlace(bucket)) Hold();
            _view.Run(phase == Phase.Resting ? FromSlot(bucket) : ThroughSlot(bucket));
            return true;
        }

        // Hoàn tác giữa chừng → cá đã về bàn: bỏ chuỗi, về dáng đứng yên (cá đang nghỉ trong ô còn ẩn hình).
        private bool Aborted()
        {
            if (!_view.Undone) return false;
            Clear();
            _view.ResetPose();
            return true;
        }

        private static bool InPlace(Bucket bucket)
        {
            var view = bucket.GetComponent<BucketView>();
            return view == null || view.IsInPlace;
        }

        // Ô vẫn đếm cá này tới lúc cất cánh (luật đã cất khỏi ô khi giao xô).
        private void Hold()
        {
            if (_held || _slots == null) return;
            _held = true;
            _slots.Hold(_slot);
        }

        private void Release()
        {
            if (!_held) return;
            _held = false;
            if (_slots != null) _slots.Release(_slot);
        }

        private void StopWaiting()
        {
            if (_waitFor != null) _waitFor.Landed -= OnBucketLanded;
            _waitFor = null;
        }

        private void OnBucketLanded() => _landed = true;

        // Cá ở yên tới khi hình xô đã vào chỗ (xô đợi hình "Đầy!" hoặc đang trượt lên tàu); phát Landed cả khi xô bị cất.
        private IEnumerator WaitBucket(Bucket bucket)
        {
            var view = bucket.GetComponent<BucketView>();
            if (view == null || view.IsInPlace) yield break;
            _landed = false;
            _waitFor = view;
            view.Landed += OnBucketLanded;
            while (!_landed && !_view.Undone) yield return null;
            StopWaiting();
        }

        private IEnumerator ToSlot()
        {
            _expected = _slots != null && _slots.Expect(_slot);
            yield return _view.Depart();
            if (Aborted()) yield break;
            yield return _view.Hop(PointPos, _config.SlotFlyTime, true);
            if (Aborted()) yield break;
            if (_expected && _slots != null) _slots.Land(_slot);
            _expected = false;
            if (_next != null && InPlace(_next)) { Release(); yield return Onward(_next); yield break; }
            _phase = Phase.Resting;
            yield return _view.Land();
            Rest();
            if (_next != null) yield return FromSlot(_next);
        }

        private IEnumerator FromSlot(Bucket bucket)
        {
            yield return WaitBucket(bucket);
            if (Aborted()) yield break;
            Release();
            _view.Unpark(PointPos);
            yield return Onward(bucket);
        }

        private IEnumerator ThroughSlot(Bucket bucket)
        {
            yield return _view.Depart();
            if (Aborted()) yield break;
            yield return _view.Hop(PointPos, _config.SlotFlyTime, true);
            if (!Aborted()) yield return Onward(bucket);
        }

        // Chặng ô → xô, rồi rơi vào xô. `leaving` chỉ khi vừa bật khỏi mặt nước: ở đây cá đã bay rồi nên không.
        private IEnumerator Onward(Bucket bucket)
        {
            _next = null;
            yield return _view.Hop(_view.BucketTop(bucket), _config.SlotHopTime, false);
            if (!Aborted()) yield return _view.Finish();
        }
    }
}
