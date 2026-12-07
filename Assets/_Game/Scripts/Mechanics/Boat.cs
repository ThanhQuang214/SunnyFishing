using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Tàu cá: chỗ đậu xô = các con Slot_*. Giữ xô nào đang ở chỗ nào.</summary>
    public class Boat : MonoBehaviour, IUndoable
    {
        private const string SlotPrefix = "Slot_";

        [Tooltip("Chỗ xô chờ lên tàu (PF_Ramp); hướng dẫn tương tác chỉ vào đây.")]
        [SerializeField] private Transform _ramp;

        private readonly List<Transform> _slots = new List<Transform>();
        private Bucket[] _buckets;

        public int SlotCount => _slots.Count;
        public Transform Ramp => _ramp;

        /// <summary>Hàng chờ lên tàu vừa đổi (QueueView trên Ramp của tàu hiện xô chờ).</summary>
        public event Action<IReadOnlyList<QueueEntry>> QueueChanged;

        /// <summary>Xô/giỏ vừa rời chỗ `slot` vì xong (trước khi ẩn); View cho hình "Đầy!" bay đi.</summary>
        public event Action<int, Bucket> Departed;

        /// <summary>Tàu vừa được hoàn tác (Load); View huỷ mọi hình đang diễn.</summary>
        public event Action Restored;

        /// <summary>BucketSpawner (ở màn) báo hàng chờ cho tàu, vì hình hàng chờ nằm trên tàu.</summary>
        public void ShowQueue(IReadOnlyList<QueueEntry> queue) => QueueChanged?.Invoke(queue);

        private void Awake()
        {
            // Slot_* nằm trong con Rock (lắc theo sóng cùng boong) — tìm ở mọi cấp, giữ thứ tự cây.
            foreach (var child in GetComponentsInChildren<Transform>(true))
                if (child.name.StartsWith(SlotPrefix)) _slots.Add(child);
            _buckets = new Bucket[_slots.Count];
        }

        public Bucket Get(int slot) => _buckets[slot];

        public bool HasEmptySlot()
        {
            foreach (var b in _buckets)
                if (b == null) return true;
            return false;
        }

        /// <summary>Đưa xô/giỏ lên chỗ `slot` (từ hàng chờ).</summary>
        public void Place(int slot, Bucket bucket)
        {
            Put(slot, bucket);
            bucket.NotifyArrived();
        }

        private void Put(int slot, Bucket bucket)
        {
            _buckets[slot] = bucket;
            bucket.transform.SetParent(_slots[slot], false);
            bucket.transform.localPosition = Vector3.zero;
            bucket.transform.localRotation = Quaternion.identity;
            bucket.gameObject.SetActive(true);
        }

        /// <summary>Cất xô/giỏ đã xong khỏi chỗ `slot`.</summary>
        public void Clear(int slot)
        {
            var b = _buckets[slot];
            _buckets[slot] = null;
            if (b == null) return;
            Departed?.Invoke(slot, b);
            b.gameObject.SetActive(false);
        }

        /// <summary>Tổng chỗ trống cho màu `color` trên tàu.</summary>
        public int SpaceFor(FishColor color)
        {
            int space = 0;
            foreach (var b in _buckets)
                if (b != null) space += b.SpaceFor(color);
            return space;
        }

        /// <summary>Xô nhận màu `color`, gần đầy trước, rồi theo thứ tự chỗ.</summary>
        public List<Bucket> ReceiversFor(FishColor color)
        {
            var list = new List<Bucket>();
            foreach (var b in _buckets)
                if (b != null && b.SpaceFor(color) > 0) list.Add(b);
            list.Sort((a, b) => a.SpaceFor(color).CompareTo(b.SpaceFor(color)));
            return list;
        }

        /// <summary>Đưa cá vào các xô cùng màu, xô gần đầy nhận trước (chạm đàn cá, booster Chọn cá).</summary>
        public void Deliver(List<Fish> fish, FishColor color)
        {
            int k = 0;
            foreach (var bucket in ReceiversFor(color))
            {
                int n = Mathf.Min(bucket.SpaceFor(color), fish.Count - k);
                for (int i = 0; i < n; i++)
                {
                    fish[k + i].Take(bucket);
                    bucket.Keep(fish[k + i]);
                }
                k += n;
                if (n > 0) bucket.Receive(n);
            }
        }

        public object Save() => (Bucket[])_buckets.Clone();

        public void Load(object state)
        {
            _buckets = (Bucket[])((Bucket[])state).Clone();
            foreach (var b in GetComponentsInChildren<Bucket>(true))
                b.gameObject.SetActive(false);
            for (int i = 0; i < _buckets.Length; i++)
                if (_buckets[i] != null) Put(i, _buckets[i]);
            Restored?.Invoke();
        }
    }
}
