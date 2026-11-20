using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Tàu cá: chỗ đậu xô = các con Slot_*. Giữ xô nào đang ở chỗ nào.</summary>
    public class Boat : MonoBehaviour, IUndoable
    {
        private const string SlotPrefix = "Slot_";

        private readonly List<Transform> _slots = new List<Transform>();
        private Bucket[] _buckets;

        public int SlotCount => _slots.Count;

        /// <summary>Hàng chờ lên tàu vừa đổi (QueueView trên Ramp của tàu hiện xô chờ).</summary>
        public event Action<IReadOnlyList<QueueEntry>> QueueChanged;

        /// <summary>BucketSpawner (ở màn) báo hàng chờ cho tàu, vì hình hàng chờ nằm trên tàu.</summary>
        public void ShowQueue(IReadOnlyList<QueueEntry> queue) => QueueChanged?.Invoke(queue);

        private void Awake()
        {
            foreach (Transform child in transform)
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

        /// <summary>Đưa xô/giỏ lên chỗ `slot`.</summary>
        public void Place(int slot, Bucket bucket)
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
            if (b != null) b.gameObject.SetActive(false);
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

        public object Save() => (Bucket[])_buckets.Clone();

        public void Load(object state)
        {
            _buckets = (Bucket[])((Bucket[])state).Clone();
            foreach (var b in GetComponentsInChildren<Bucket>(true))
                b.gameObject.SetActive(false);
            for (int i = 0; i < _buckets.Length; i++)
                if (_buckets[i] != null) Place(i, _buckets[i]);
        }
    }
}
