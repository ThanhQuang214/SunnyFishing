using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình khi chọn giỏ (nghe LevelSession.Changed, chỉ đọc): giỏ nhấc lên nhún, xô đổ vào được nhún nhẹ, đàn thả ra
    /// biển được gợn nước theo nhịp, tiếng chọn. Bỏ chọn (chạm chỗ khác, đi nước, hoàn tác, booster, sinh màn) → về như cũ.</summary>
    public class SelectionView : MonoBehaviour
    {
        [Tooltip("Phiên chơi (cùng PF_Systems).")]
        [SerializeField] private LevelSession _session;

        [Tooltip("Tiếng lúc chọn giỏ.")]
        [SerializeField] private RandomSound _selectSound;

        [Tooltip("Tiếng lúc bỏ chọn (chạm lại giỏ / chỗ trống); đi nước, hoàn tác, booster không phát.")]
        [SerializeField] private RandomSound _deselectSound;

        [Tooltip("Khoảng cách giữa hai nhịp gợn nước ở đàn thả ra biển được (giây).")]
        [SerializeField, Min(0.2f)] private float _hintInterval = 1.1f;

        private readonly List<BucketView> _targets = new List<BucketView>();
        private readonly List<FishHintView> _fish = new List<FishHintView>();
        private Bucket _basket; // giỏ hoặc xô mục tiêu đang chọn
        private BucketView _basketView;
        private Coroutine _pulse;
        private int _movesAtSelect;
        private int _undoAtSelect;

        private void OnEnable()
        {
            if (_session != null) _session.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (_session != null) _session.Changed -= Refresh;
            Clear();
        }

        private void Refresh()
        {
            var selected = _session.Selected;
            var basket = selected != null ? selected.GetComponentInParent<Bucket>() : null;
            if (basket == _basket) return;
            if (basket == null && WasDeselected() && _deselectSound != null) _deselectSound.Play();
            Clear();
            if (basket == null) return;
            (_basket, _movesAtSelect, _undoAtSelect) = (basket, _session.Moves, _session.UndoLeft);
            _basketView = basket.GetComponent<BucketView>();
            if (_basketView != null) _basketView.SetSelected(true);
            if (_selectSound != null) _selectSound.Play();
            CollectTargets(basket);
            if (_fish.Count > 0) _pulse = StartCoroutine(Pulse());
        }

        // Bỏ chọn thật = giỏ vẫn còn đó, chưa đi nước / hoàn tác / bật booster (những việc đó có tiếng riêng).
        private bool WasDeselected() =>
            _basket != null && _basket.isActiveAndEnabled && _session.Moves == _movesAtSelect
            && _session.UndoLeft == _undoAtSelect && _session.ActiveBooster < 0;

        private void CollectTargets(Bucket basket)
        {
            foreach (var move in _session.Hints.CollectMoves())
            {
                if (move.Source != basket) continue;
                var bucket = move.Target.GetComponent<BucketView>();
                if (bucket != null) { bucket.SetTarget(true); _targets.Add(bucket); continue; }
                var fish = move.Target.GetComponent<Fish>();
                if (fish != null) AddSchool(fish);
            }
        }

        private void AddSchool(Fish fish)
        {
            foreach (var f in _session.Context.Board.GetSchool(fish))
                if (f.TryGetComponent(out FishHintView view)) _fish.Add(view);
        }

        private IEnumerator Pulse()
        {
            var wait = new WaitForSeconds(_hintInterval);
            while (true)
            {
                foreach (var f in _fish)
                    if (f != null) f.Play();
                yield return wait;
            }
        }

        private void Clear()
        {
            if (_pulse != null) StopCoroutine(_pulse);
            _pulse = null;
            if (_basketView != null) _basketView.SetSelected(false);
            foreach (var t in _targets)
                if (t != null) t.SetTarget(false);
            _targets.Clear();
            _fish.Clear();
            _basket = null;
            _basketView = null;
        }
    }
}
