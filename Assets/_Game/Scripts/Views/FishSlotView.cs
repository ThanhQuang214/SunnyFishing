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
        private int _heldSlot = -1; // ô đã Hold / Expect (nhớ riêng vì Bind có thể đổi _slot giữa chừng → trả nhầm ô)
        private int _expSlot = -1;
        private bool _held => _heldSlot >= 0;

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
            _fish.Returned += Clear; // về bàn: bỏ giữ / chờ ở FishQueueView
        }

        private void OnDestroy()
        {
            if (_fish == null) return;
            _fish.Waiting -= OnWaiting;
            _fish.Passing -= OnPassing;
            _fish.Resting -= OnResting;
            _fish.Returned -= Clear;
        }

        // Ẩn (hoàn tác, đổi màn) → bỏ trạng thái; Rest bật lại rồi đặt lại.
        private void OnDisable() => Clear();

        private void Clear()
        {
            Release();
            _phase = Phase.None;
            _pass = -1;
            _next = null;
            Land(); // trả phần chờ bay tới ô, không để rò
        }

        private void Land()
        {
            if (!_expected) return;
            _expected = false;
            if (_slots != null) _slots.Land(_expSlot);
        }

        private void Bind(int slot)
        {
            _slot = slot;
            _slots = _fish.Queue != null ? _fish.Queue.GetComponentInChildren<FishQueueView>(true) : null;
        }

        private void OnWaiting(int slot)
        {
            Clear(); // trạng thái mới thay chuỗi cũ (Run sẽ dừng nó) → trả phần giữ / phần chờ cũ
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
            if (_held) UndoHold();
            Bind(slot);
            Rest();
        }

        // Cá đã được giao xô (đang giữ) mà Load đưa về ô = luật quay lui: bỏ giao xô, trả phần giữ.
        // Cá đang bay vào ô thì để chuỗi chạy tiếp (chỉ bỏ _next); cá đã nghỉ chờ xô thì dừng chuỗi.
        private void UndoHold()
        {
            _next = null;
            if (_phase != Phase.ToSlot) _view.ResetPose();
            Release();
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
            if (phase == Phase.Resting) Hold(); // xô đích có thể đi mất ngay sau đó → luôn giữ, FromSlot sẽ Release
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

        // Ô vẫn đếm cá này tới lúc cất cánh (luật đã cất khỏi ô khi giao xô).
        private void Hold()
        {
            if (_held || _slots == null) return;
            _heldSlot = _slot;
            _slots.Hold(_slot);
        }

        private void Release()
        {
            if (!_held) return;
            int slot = _heldSlot;
            _heldSlot = -1;
            if (_slots != null) _slots.Release(slot);
        }

        // Cá ở yên tới khi xô đích nhận được cá (xô vào chỗ, hoặc hình xô cũ ở chỗ đó đã POP); hoàn tác thì thôi đợi.
        private IEnumerator WaitReady()
        {
            while (!_view.TargetReady && !_view.Undone) yield return null;
        }

        private IEnumerator ToSlot()
        {
            _expected = _slots != null && _slots.Expect(_slot);
            _expSlot = _slot;
            yield return _view.Depart();
            if (Aborted()) yield break;
            yield return _view.Hop(PointPos, _config.SlotFlyTime, true);
            if (Aborted()) yield break;
            Land();
            if (_next != null && _view.TargetReady) { Release(); yield return Onward(_next); yield break; }
            _phase = Phase.Resting;
            yield return _view.Land();
            Rest();
            if (_next != null) yield return FromSlot(_next);
        }

        private IEnumerator FromSlot(Bucket bucket)
        {
            yield return WaitReady();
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
            if (Aborted()) yield break;
            yield return WaitReady();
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
