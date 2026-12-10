using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Kết quả thử một seed bộ sinh xô (hoặc kiểm danh sách đang lưu).</summary>
    public class BucketListResult
    {
        public int Seed;
        /// <summary>Bot tham lam thắng khi chơi với bộ sinh (lúc ghi dãy xô).</summary>
        public bool GeneratorWon;
        /// <summary>Bot tham lam thắng khi xô lấy từ danh sách (được phép thua: bộ sinh khó thì tham lam không đủ).</summary>
        public bool GreedyWon;
        /// <summary>Bot RolloutSearch thắng khi xô lấy từ danh sách — điều kiện hợp lệ.</summary>
        public bool SmartWon;
        public int GreedyMoves, SmartMoves;
        public long Ms;
        public int RandomWins, RandomRuns;
        /// <summary>null = tổng sức chứa từng màu khớp số cá.</summary>
        public string CapacityError;
        public List<BucketSpec> Buckets = new List<BucketSpec>();

        public bool Valid => GeneratorWon && SmartWon && CapacityError == null;
        public int RandomRate => RandomRuns == 0 ? 0 : Mathf.RoundToInt(100f * RandomWins / RandomRuns);

        /// <summary>Số xô sức chứa ≤ 2 (xô lẻ — dãy nhiều xô lẻ khó đọc, dễ vỡ).</summary>
        public int SmallBuckets
        {
            get
            {
                int n = 0;
                foreach (var b in Buckets) n += b.Capacity <= 2 ? 1 : 0;
                return n;
            }
        }
    }

    /// <summary>Tạo + kiểm danh sách xô cố định: bot tham lam chơi với bộ sinh (seed cho trước) → ghi dãy xô
    /// → chơi lại bằng danh sách (bot thông minh phải thắng) → tỉ lệ thắng bot ngẫu nhiên. Chạy trong Play Mode
    /// trên LevelSession của scene; dùng bản sao LevelData nên không sửa asset (ghi asset là việc của Editor).</summary>
    public class BucketListSearch
    {
        private readonly LevelSession _session;

        public BucketListSearch(LevelSession session) => _session = session;

        /// <summary>Ghi dãy xô với seed `seed` rồi kiểm lại.</summary>
        public BucketListResult Evaluate(LevelData data, int seed, int randomRuns, bool smart = false)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var clone = Object.Instantiate(data);
            clone.SetGeneratorSeed(seed);
            clone.SetBuckets(null);
            var r = new BucketListResult { Seed = seed };
            r.GeneratorWon = Record(clone, r.Buckets, smart);
            clone.SetBuckets(r.Buckets);
            Check(clone, randomRuns, r);
            Finish(data, clone);
            r.Ms = watch.ElapsedMilliseconds;
            return r;
        }

        /// <summary>Kiểm danh sách xô đang lưu của màn (không ghi lại).</summary>
        public BucketListResult Verify(LevelData data, int randomRuns)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var clone = Object.Instantiate(data);
            var r = new BucketListResult { Seed = data.Generator.Seed, GeneratorWon = true };
            r.Buckets.AddRange(data.Buckets);
            Check(clone, randomRuns, r);
            Finish(data, clone);
            r.Ms = watch.ElapsedMilliseconds;
            return r;
        }

        /// <summary>Tổng sức chứa từng màu phải bằng số cá màu đó (trên lưới + trong giỏ). null = khớp.</summary>
        public static string CheckCapacity(LevelContext ctx, IReadOnlyList<BucketSpec> buckets)
        {
            var need = new Dictionary<FishColor, int>();
            foreach (var f in ctx.Board.Fish) Add(need, f.Color, 1);
            foreach (var b in buckets) Add(need, b.Color, -b.Capacity);
            string error = null;
            foreach (var pair in need)
            {
                if (pair.Value == 0) continue;
                string code = pair.Key != null ? pair.Key.Code : "?";
                error += $"{code}: {(pair.Value > 0 ? "thiếu" : "thừa")} {Mathf.Abs(pair.Value)} chỗ; ";
            }
            return error;
        }

        private bool Record(LevelData clone, List<BucketSpec> into, bool smart)
        {
            _session.Play(clone);
            if (_session.Context == null) return false;
            if (smart) LevelBot.PlaySmart(_session);
            else LevelBot.PlayGreedy(_session);
            foreach (var e in _session.Context.Spawner.Planned)
                into.Add(new BucketSpec(e.Color, e.Capacity));
            return _session.Status == LevelStatus.Won;
        }

        private void Check(LevelData clone, int randomRuns, BucketListResult r)
        {
            _session.Play(clone);
            if (_session.Context == null) return;
            r.CapacityError = CheckCapacity(_session.Context, clone.Buckets);
            r.GreedyMoves = LevelBot.PlayGreedy(_session);
            r.GreedyWon = _session.Status == LevelStatus.Won;
            _session.Play(clone);
            r.SmartMoves = LevelBot.PlaySmart(_session);
            r.SmartWon = _session.Status == LevelStatus.Won;
            r.RandomRuns = randomRuns;
            for (int run = 0; run < randomRuns; run++)
            {
                _session.Play(clone);
                if (LevelBot.PlayRandom(_session, new System.Random(run))) r.RandomWins++;
            }
        }

        // Trả màn gốc về scene rồi bỏ bản sao (bản sao không thuộc màn đang chơi).
        private void Finish(LevelData original, LevelData clone)
        {
            _session.Play(original);
            Object.Destroy(clone);
        }

        private static void Add(Dictionary<FishColor, int> map, FishColor color, int n)
        {
            map.TryGetValue(color, out var v);
            map[color] = v + n;
        }
    }
}
