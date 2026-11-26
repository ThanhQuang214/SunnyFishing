using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hàng chờ xô: giỏ có sẵn lên trước, sau đó lấy lần lượt từ danh sách xô cố định của màn (GAME_DESIGN mục 2).
    /// Danh sách trống → sinh xô theo trạng thái bàn (BucketPlanner, seed cố định) — chỉ để công cụ tạo danh sách.</summary>
    public class BucketSpawner : MonoBehaviour, IUndoable
    {
        [Tooltip("Prefab xô (PF_Bucket) sinh lúc chạy.")]
        [SerializeField] private Bucket _bucketPrefab;
        [Tooltip("Xô mục tiêu (PF_TargetBucket): màn có ô mục tiêu giữ chỗ đầu tàu cho nó (GAME_DESIGN luật 13).")]
        [SerializeField] private TargetBucket _targetBucketPrefab;

        [Header("Bộ sinh xô (công cụ; LevelData.Configure ghi đè)")]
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
        [Tooltip("Số xô chờ hiện trước trên Ramp cạnh tàu.")]
        [SerializeField, Min(1)] private int _queueLength = 2;

        private readonly List<QueueEntry> _queue = new List<QueueEntry>();
        private readonly List<Bucket> _pool = new List<Bucket>();
        private LevelContext _ctx;
        private BucketPlanner _planner;
        private SeededRandom _rng;
        private bool _started;
        private readonly List<BucketSpec> _sequence = new List<BucketSpec>();
        private readonly List<QueueEntry> _planned = new List<QueueEntry>();
        private int _next;
        private TargetBucketSlot _targets;

        public int CapMin => _capMin;
        public int CapMax => _capMax;
        public int Slack => _slack;
        public float Blind => _blind;
        public int MaxDeficit => _maxDeficit;
        public int Depth => _depth;
        public bool Started => _started;
        public SeededRandom Rng => _rng;
        public IReadOnlyList<QueueEntry> Queue => _queue;
        public bool UsesSequence => _sequence.Count > 0;
        /// <summary>Xô bộ sinh đã quyết từ lúc mở màn (công cụ ghi lại thành danh sách cố định).</summary>
        public IReadOnlyList<QueueEntry> Planned => _planned;

        /// <summary>Thông số bộ sinh + danh sách xô cố định từ LevelData. Gọi trước Init.</summary>
        public void Configure(BucketGenParams p, IReadOnlyList<BucketSpec> sequence)
        {
            _seed = p.Seed; _capMin = p.CapMin; _capMax = p.CapMax; _slack = p.Slack;
            _blind = p.Blind; _maxDeficit = p.MaxDeficit; _depth = p.Depth;
            _sequence.Clear();
            if (sequence != null) _sequence.AddRange(sequence);
        }

        /// <summary>Đưa giỏ lên tàu / vào hàng chờ, nạp xô. Gọi khi sinh màn.</summary>
        public void Init(LevelContext ctx, IReadOnlyList<Basket> baskets)
        {
            _ctx = ctx;
            _rng = new SeededRandom(_seed + ctx.SeedOffset);
            _planner = new BucketPlanner(this, ctx);
            _queue.Clear();
            _planned.Clear();
            _next = 0;
            _started = false;
            SetupTargets();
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
                if (s == TargetBucketSlot.Slot && _targets != null && _targets.TryPlace()) continue;
                if (_queue.Count == 0) TopUp();
                if (_queue.Count == 0) break;
                var entry = _queue[0];
                _queue.RemoveAt(0);
                _ctx.Boat.Place(s, Materialize(entry));
                TopUp();
            }
            _ctx.Boat.ShowQueue(_queue);
        }

        private void PlaceBaskets(IReadOnlyList<Basket> baskets)
        {
            int slot = 0;
            foreach (var b in baskets)
            {
                while (slot < _ctx.Boat.SlotCount && _ctx.Boat.Get(slot) != null) slot++;
                if (slot < _ctx.Boat.SlotCount) _ctx.Boat.Place(slot++, b);
                else EnqueueBasket(b);
            }
        }

        // Màn có ô mục tiêu: xô mục tiêu lên chỗ đầu tàu trước cả giỏ.
        private void SetupTargets()
        {
            _targets = null;
            var cells = _ctx.Level.GetComponentsInChildren<TargetCell>(true);
            if (cells.Length == 0 || _targetBucketPrefab == null) return;
            var bucket = Instantiate(_targetBucketPrefab, _ctx.Boat.transform);
            _targets = new TargetBucketSlot(bucket, _ctx.Boat, cells);
            _targets.TryPlace();
        }

        private void EnqueueBasket(Basket b)
        {
            _queue.Add(new QueueEntry(b));
            b.gameObject.SetActive(false);
        }

        private void TopUp()
        {
            while (_queue.Count < _queueLength && TryNext(out var entry))
                _queue.Add(entry);
        }

        private bool TryNext(out QueueEntry entry)
        {
            entry = default;
            if (UsesSequence)
            {
                if (_next >= _sequence.Count) return false;
                var spec = _sequence[_next++];
                entry = new QueueEntry(spec.Color, spec.Capacity);
                return true;
            }
            if (!_planner.TryPlan(out entry)) return false;
            _planned.Add(entry);
            return true;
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
            Rng = _rng.State, Started = _started, Next = _next, Planned = _planned.Count, Queue = _queue.ToArray(),
            TargetNext = _targets != null ? _targets.Next : 0,
        };

        public void Load(object state)
        {
            var s = (State)state;
            _rng.State = s.Rng;
            _started = s.Started;
            _next = s.Next;
            if (_targets != null) _targets.Next = s.TargetNext;
            // Bot nhìn trước rồi hoàn tác: bỏ các xô sinh trong nhánh đã huỷ.
            if (_planned.Count > s.Planned) _planned.RemoveRange(s.Planned, _planned.Count - s.Planned);
            _queue.Clear();
            _queue.AddRange(s.Queue);
            if (_ctx != null) _ctx.Boat.ShowQueue(_queue);
        }

        private struct State
        {
            public uint Rng;
            public bool Started;
            public int Next;
            public int TargetNext;
            public int Planned;
            public QueueEntry[] Queue;
        }
    }
}
