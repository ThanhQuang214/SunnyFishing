using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Ramp cạnh tàu: hiện các xô/giỏ kế tiếp trong hàng chờ (nghe Boat.QueueChanged).
    /// Đặt trong PF_Boat (PF_Ramp lồng) để đi cùng tàu.</summary>
    public class QueueView : MonoBehaviour
    {
        [Tooltip("Chỗ chờ theo thứ tự: phần tử 0 = xô lên tàu kế tiếp.")]
        [SerializeField] private QueueItemView[] _items = new QueueItemView[0];

        private Boat _boat;

        private void Awake()
        {
            _boat = GetComponentInParent<Boat>();
            if (_boat == null)
            {
                Debug.LogError("QueueView phải nằm trong PF_Boat.", this);
                return;
            }
            _boat.QueueChanged += Refresh;
            Refresh(null);
        }

        private void OnDestroy()
        {
            if (_boat != null) _boat.QueueChanged -= Refresh;
        }

        private void Refresh(IReadOnlyList<QueueEntry> queue)
        {
            int count = queue != null ? queue.Count : 0;
            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i] == null) continue;
                if (i < count) _items[i].Show(queue[i]);
                else _items[i].Hide();
            }
        }
    }
}
