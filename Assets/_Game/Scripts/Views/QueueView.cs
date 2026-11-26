using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Ramp cạnh tàu: hiện các xô/giỏ kế tiếp trong hàng chờ (nghe Boat.QueueChanged).
    /// Luật đổi hàng chờ ngay khi xô lên tàu, nhưng hình đợi tới khi hình xô đầy diễn xong (lúc xô mới bay lên tàu):
    /// xô chỗ sau trượt lên chỗ trước, xô mới POP ra. Đặt trong PF_Boat (PF_Ramp lồng) để đi cùng tàu.</summary>
    public class QueueView : MonoBehaviour
    {
        [Tooltip("Chỗ chờ theo thứ tự: phần tử 0 = xô lên tàu kế tiếp.")]
        [SerializeField] private QueueItemView[] _items = new QueueItemView[0];

        [Tooltip("Bật InstantMode → đổi ngay, không diễn.")]
        [SerializeField] private GameConfig _config;

        private readonly List<QueueEntry> _latest = new List<QueueEntry>();
        private Boat _boat;
        private BoatBucketsView _boatView;
        private Coroutine _pending;

        private void Awake()
        {
            _boat = GetComponentInParent<Boat>();
            if (_boat == null)
            {
                Debug.LogError("QueueView phải nằm trong PF_Boat.", this);
                return;
            }
            _boatView = _boat.GetComponent<BoatBucketsView>();
            _boat.QueueChanged += OnQueueChanged;
            Apply(false);
        }

        private void OnDestroy()
        {
            if (_boat != null) _boat.QueueChanged -= OnQueueChanged;
        }

        private void OnDisable() => _pending = null;

        private void OnQueueChanged(IReadOnlyList<QueueEntry> queue)
        {
            // Spawner giữ và sửa tiếp danh sách này → chép lại.
            _latest.Clear();
            if (queue != null) _latest.AddRange(queue);
            bool instant = _config == null || _config.InstantMode || !isActiveAndEnabled || _boatView == null;
            if (instant) { Apply(false); return; }
            if (_pending == null) _pending = StartCoroutine(ApplyWhenFree());
        }

        private IEnumerator ApplyWhenFree()
        {
            while (_boatView.AnySlotBusy) yield return null;
            _pending = null;
            Apply(true);
        }

        private void Apply(bool animate)
        {
            for (int i = 0; i < _items.Length; i++)
            {
                var item = _items[i];
                if (item == null) continue;
                if (i >= _latest.Count) { item.Hide(); continue; }
                var entry = _latest[i];
                if (!animate || item.Shows(entry)) { item.Show(entry); continue; }
                var next = i + 1 < _items.Length ? _items[i + 1] : null;
                bool shifted = next != null && next.Shows(entry);
                item.Show(entry);
                if (shifted) item.SlideFrom(next.transform.position);
                else item.Pop();
            }
        }
    }
}
