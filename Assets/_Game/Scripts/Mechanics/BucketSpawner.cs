using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hàng chờ xô: giỏ có sẵn lên trước, sau đó sinh xô theo trạng thái bàn (GAME_DESIGN mục 2). Seed cố định.</summary>
    public class BucketSpawner : MonoBehaviour, IUndoable
    {
        [Tooltip("Prefab xô (PF_Bucket) sinh lúc chạy.")]
        [SerializeField] private Bucket _bucketPrefab;

        [Header("Luật sinh xô")]
        [SerializeField] private int _seed = 1;
        [Tooltip("Sức chứa nhỏ nhất / lớn nhất.")]
        [SerializeField, Min(1)] private int _capMin = 8;
        [SerializeField, Min(1)] private int _capMax = 12;
        [Tooltip("Tổng thiếu hụt cho phép: cá các xô cần mà chưa lấy được ngay.")]
        [SerializeField, Min(0)] private int _slack = 3;
        [Tooltip("Trọng số chọn màu chưa lấy được ngay nhưng nằm trong `depth` lớp phía trước.")]
        [SerializeField, Min(0)] private float _blind;
        [Tooltip("Số xô thiếu hụt cùng lúc (lúc mở màn luôn ≤ số chỗ − 1).")]
        [SerializeField, Min(0)] private int _maxDeficit = 2;
        [Tooltip("Số lớp nhìn trước cho xô mù.")]
        [SerializeField, Min(1)] private int _depth = 1;
        [Tooltip("Số xô chờ hiện trước ở mũi tàu.")]
        [SerializeField, Min(1)] private int _queueLength = 2;

        private readonly List<QueueEntry> _queue = new List<QueueEntry>();
        private readonly List<Bucket> _pool = new List<Bucket>();
        private LevelContext _ctx;
        private BucketPlanner _planner;
        private SeededRandom _rng;
        private bool _started;

        public int CapMin => _capMin;
        public int CapMax => _capMax;
        public int Slack => _slack;
        public float Blind => _blind;
        public int MaxDeficit => _maxDeficit;
        public int Depth => _depth;
        public bool Started => _started;
        public SeededRandom Rng => _rng;
        public IReadOnlyList<QueueEntry> Queue => _queue;

        /// <summary>Đưa giỏ lên tàu / vào hàng chờ, nạp xô. Gọi khi sinh màn.</summary>
        public void Init(LevelContext ctx, IReadOnlyList<Basket> baskets)
        {
            _ctx = ctx;
            _rng = new SeededRandom(_seed + ctx.SeedOffset);
            _planner = new BucketPlanner(this, ctx);
            _queue.Clear();
            _started = false;
            PlaceBaskets(baskets);
            Refill();
            _started = true;
        }

        /// <summary>Lấp chỗ trống trên tàu từ hàng chờ, giữ hàng chờ đủ dài.</summary>
        public void Refill()
        {
            TopUp();
            for (int s = 0; s < _ctx.Boat.SlotCount; s++)
            {
                if (_ctx.Boat.Get(s) != null) continue;
                if (_queue.Count == 0) TopUp();
                if (_queue.Count == 0) break;
                var entry = _queue[0];
                _queue.RemoveAt(0);
                _ctx.Boat.Place(s, Materialize(entry));
                TopUp();
            }
        }

        private void PlaceBaskets(IReadOnlyList<Basket> baskets)
        {
            int slot = 0;
            foreach (var b in baskets)
            {
                if (slot < _ctx.Boat.SlotCount) _ctx.Boat.Place(slot++, b);
                else EnqueueBasket(b);
            }
        }

        private void EnqueueBasket(Basket b)
        {
            _queue.Add(new QueueEntry(b));
            b.gameObject.SetActive(false);
        }

        private void TopUp()
        {
            while (_queue.Count < _queueLength && _planner.TryPlan(out var entry))
                _queue.Add(entry);
        }

        private Bucket Materialize(QueueEntry entry)
        {
            if (entry.IsBasket) return entry.Basket;
            var bucket = FreeBucket();
            bucket.Setup(entry.Color, entry.Capacity);
            return bucket;
        }

        // Xô đã cất (ẩn) được dùng lại; không Destroy trong màn.
        private Bucket FreeBucket()
        {
            foreach (var b in _pool)
                if (!b.gameObject.activeSelf) return b;
            var created = Instantiate(_bucketPrefab, _ctx.Boat.transform);
            _pool.Add(created);
            return created;
        }

        public object Save() => new State
        {
            Rng = _rng.State, Started = _started, Queue = _queue.ToArray(),
        };

        public void Load(object state)
        {
            var s = (State)state;
            _rng.State = s.Rng;
            _started = s.Started;
            _queue.Clear();
            _queue.AddRange(s.Queue);
        }

        private struct State
        {
            public uint Rng;
            public bool Started;
            public QueueEntry[] Queue;
        }
    }
}
