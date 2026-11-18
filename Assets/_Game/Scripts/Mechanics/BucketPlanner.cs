using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Chọn màu + sức chứa cho xô kế tiếp theo trạng thái bàn (port genBox của engine.js).</summary>
    public class BucketPlanner
    {
        private readonly BucketSpawner _spawner;
        private readonly LevelContext _ctx;
        private readonly Dictionary<FishColor, ColorInfo> _info = new Dictionary<FishColor, ColorInfo>();
        private readonly List<Candidate> _candidates = new List<Candidate>();
        private int _deficit;

        public BucketPlanner(BucketSpawner spawner, LevelContext ctx)
        {
            _spawner = spawner;
            _ctx = ctx;
        }

        public bool TryPlan(out QueueEntry entry)
        {
            entry = default;
            CollectStats();
            int extra = ExtraAllowance();
            BuildCandidates(extra);
            if (_candidates.Count == 0) return false;
            var pick = Pick();
            entry = new QueueEntry(pick.Color, ChooseCapacity(pick, extra));
            return true;
        }

        // Nguồn cung (cá trên bàn + giỏ không phải "sea"), đã hứa (xô đang chờ cá), lấy được ngay.
        private void CollectStats()
        {
            _info.Clear();
            foreach (var f in _ctx.Board.Fish)
                if (f.OnBoard) Get(f.Color).Supply++;
            for (int s = 0; s < _ctx.Boat.SlotCount; s++)
                AddBoatBucket(_ctx.Boat.Get(s));
            foreach (var q in _spawner.Queue)
                AddQueued(q);
            _deficit = 0;
            foreach (var pair in _info)
                ComputeFree(pair.Key, pair.Value);
        }

        private void AddBoatBucket(Bucket b)
        {
            if (b == null || b.Color == null) return;
            var info = Get(b.Color);
            info.Supply += b.Supply;
            info.PreBoat += b.Supply;
            info.Committed += b.Demand;
        }

        private void AddQueued(QueueEntry q)
        {
            if (q.Color == null) return;
            var info = Get(q.Color);
            info.Supply += q.Supply;
            info.Committed += q.Demand;
        }

        private void ComputeFree(FishColor color, ColorInfo info)
        {
            if (info.Supply == 0) return;
            info.Free = _ctx.Supply.Availability(color) + info.PreBoat - info.Committed;
            info.Uncommitted = info.Supply - info.Committed;
            if (info.Free < 0) _deficit -= info.Free;
        }

        // Số cá được phép vượt lượng lấy được ngay; 0 nếu đã đủ số xô thiếu hụt.
        private int ExtraAllowance()
        {
            var left = new Dictionary<FishColor, int>();
            foreach (var pair in _info)
                left[pair.Key] = pair.Value.Supply == 0 ? 0 : Mathf.Max(0, pair.Value.Free + pair.Value.Committed);
            int deficitBuckets = 0;
            for (int s = 0; s < _ctx.Boat.SlotCount; s++)
                deficitBuckets += CountDeficit(_ctx.Boat.Get(s), left);
            foreach (var q in _spawner.Queue)
                if (!q.IsBasket && Short(q.Color, q.Capacity, left)) deficitBuckets++;
            int limit = _spawner.Started ? _spawner.MaxDeficit : _ctx.Boat.SlotCount - 1;
            return deficitBuckets >= limit ? 0 : Mathf.Max(0, _spawner.Slack - _deficit);
        }

        private static int CountDeficit(Bucket b, Dictionary<FishColor, int> left)
        {
            if (b == null) return 0;
            if (b.FishLeft > 0) return 1;
            return b.Demand > 0 && Short(b.Color, b.Demand, left) ? 1 : 0;
        }

        private static bool Short(FishColor color, int need, Dictionary<FishColor, int> left)
        {
            left.TryGetValue(color, out var have);
            int got = Mathf.Min(need, have);
            left[color] = have - got;
            return got < need;
        }

        private void BuildCandidates(int extra)
        {
            _candidates.Clear();
            var near = _spawner.Blind > 0 && extra >= 2 ? _ctx.Supply.NearAvailability(_spawner.Depth) : null;
            var colors = new List<FishColor>(_info.Keys);
            colors.Sort((a, b) => string.CompareOrdinal(a.Code, b.Code));
            int blindCount = 0;
            foreach (var c in colors)
                blindCount += TryAddCandidate(c, near) ? 1 : 0;
            for (int i = 0; i < _candidates.Count; i++)
                if (_candidates[i].Blind) _candidates[i].Weight = _spawner.Blind / blindCount;
        }

        // Trả về true nếu thêm một ứng viên "mù".
        private bool TryAddCandidate(FishColor color, Dictionary<FishColor, int> near)
        {
            var info = _info[color];
            if (info.Supply == 0 || info.Uncommitted <= 0) return false;
            if (info.Free >= 1)
            {
                int want = Mathf.Min(_spawner.CapMin, info.Uncommitted);
                float w = info.Free >= want ? info.Free + 3f : info.Free + 0.5f;
                _candidates.Add(new Candidate { Color = color, Uncommitted = info.Uncommitted, Free = info.Free, Weight = w });
                return false;
            }
            if (near == null || !near.TryGetValue(color, out var n) || n - info.Committed < 1) return false;
            _candidates.Add(new Candidate { Color = color, Uncommitted = info.Uncommitted, Blind = true });
            return true;
        }

        private Candidate Pick()
        {
            float total = 0f;
            foreach (var c in _candidates) total += c.Weight;
            double x = _spawner.Rng.Next() * total;
            foreach (var c in _candidates)
            {
                x -= c.Weight;
                if (x <= 0) return c;
            }
            return _candidates[0];
        }

        private int ChooseCapacity(Candidate pick, int extra)
        {
            int lo = _spawner.CapMin, hi = _spawner.CapMax;
            int limit = pick.Free + extra;
            int maxCap = Mathf.Max(1, Mathf.Min(hi, Mathf.Min(pick.Uncommitted, limit)));
            int minCap = Mathf.Min(lo, maxCap);
            int cap = _spawner.Rng.Range(minCap, maxCap);
            if (extra > 0) cap = Mathf.Max(cap, _spawner.Rng.Range(minCap, maxCap));
            // Phần dư nhỏ gộp vào xô này để không còn xô lẻ vài con.
            int rem = pick.Uncommitted - cap;
            if (rem > 0 && rem < (lo + 1) / 2 && cap + rem <= limit && cap + rem <= hi + 3) cap += rem;
            return cap;
        }

        private ColorInfo Get(FishColor color)
        {
            if (!_info.TryGetValue(color, out var info)) _info[color] = info = new ColorInfo();
            return info;
        }

        private class ColorInfo
        {
            public int Supply, Committed, PreBoat, Free, Uncommitted;
        }

        private class Candidate
        {
            public FishColor Color;
            public int Uncommitted, Free;
            public float Weight;
            public bool Blind;
        }
    }
}
