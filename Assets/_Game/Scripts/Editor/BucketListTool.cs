using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SunnyFishing.Editor
{
    /// <summary>Công cụ danh sách xô cố định (GAME_DESIGN mục 2–3). Chạy trong Play Mode của scene Main:
    /// thử nhiều seed bộ sinh, kiểm lại bằng bot, ghi seed đã chọn vào LevelData. Gọi từ Level Editor, menu hoặc
    /// script-execute. Mỗi khung hình chỉ làm một việc (một seed / một màn) để màn cũ kịp huỷ — chạy dồn trong một
    /// khung làm Unity cạn bộ nhớ. Xong thì ghi Console dòng bắt đầu bằng "[BucketList]".</summary>
    public static class BucketListTool
    {
        public const int DefaultRuns = 16;
        private const string Tag = "[BucketList]";

        private static readonly Queue<System.Func<BucketListSearch, string>> Steps = new Queue<System.Func<BucketListSearch, string>>();
        private static readonly List<BucketListResult> Results = new List<BucketListResult>();
        private static StringBuilder _report;
        private static string _title;
        private static bool _sort;
        private static int _total;

        public static bool Busy => Steps.Count > 0;
        /// <summary>Số bước đã xong / tổng số bước của lượt đang chạy.</summary>
        public static string Progress => $"{_total - Steps.Count}/{_total}";
        /// <summary>Bảng kết quả của lần chạy gần nhất (đầy đủ khi Busy = false).</summary>
        public static string Report { get; private set; } = "";
        /// <summary>Màn và kết quả (đã xếp hạng) của lượt Search / Verify gần nhất — Level Editor hiện bảng + nút Ghi.</summary>
        public static LevelData LastLevel { get; private set; }
        public static IReadOnlyList<BucketListResult> LastResults => Results;

        public static string Search(int levelIndex, int seedFrom, int count, int randomRuns = DefaultRuns, bool smart = false) =>
            Begin(out var session) ? Search(session.LevelAt(levelIndex), seedFrom, count, randomRuns, smart) : Report;

        /// <summary>Thử `count` seed từ `seedFrom`; bảng xếp theo hợp lệ, tỉ lệ thắng bot ngẫu nhiên cao, ít xô lẻ.</summary>
        public static string Search(LevelData data, int seedFrom, int count, int randomRuns = DefaultRuns, bool smart = false)
        {
            if (!Begin(out _)) return Report;
            Start(data, $"{data.name} — seed {seedFrom}..{seedFrom + count - 1}, đang lưu seed {data.Generator.Seed}", true);
            for (int i = 0; i < count; i++)
            {
                int seed = seedFrom + i;
                Steps.Enqueue(s => Collect(SearchLog(data, s.Evaluate(data, seed, randomRuns, smart))));
            }
            return Started();
        }

        public static string Apply(int levelIndex, int seed, int randomRuns = DefaultRuns, bool smart = false) =>
            Begin(out var session) ? Apply(session.LevelAt(levelIndex), seed, randomRuns, smart) : Report;

        /// <summary>Tạo lại dãy xô của `seed` rồi ghi vào màn nếu hợp lệ.</summary>
        public static string Apply(LevelData data, int seed, int randomRuns = DefaultRuns, bool smart = false)
        {
            if (!Begin(out _)) return Report;
            Start(null, $"{data.name} — ghi seed {seed}", false);
            Steps.Enqueue(s => Write(data, s.Evaluate(data, seed, randomRuns, smart)));
            return Started();
        }

        /// <summary>Kiểm danh sách đang lưu của một màn (bot tham lam + ngẫu nhiên).</summary>
        public static string Verify(LevelData data, int randomRuns = DefaultRuns)
        {
            if (!Begin(out _)) return Report;
            Start(data, $"{data.name} — kiểm danh sách đang lưu", false);
            Steps.Enqueue(s => Collect(s.Verify(data, randomRuns)));
            return Started();
        }

        /// <summary>Kiểm danh sách đang lưu của mọi màn trong LevelCatalog.</summary>
        public static string VerifyAll(int randomRuns = DefaultRuns)
        {
            if (!Begin(out var session)) return Report;
            Start(null, "Danh sách xô đang lưu", false);
            for (int i = 0; i < session.LevelCount; i++)
            {
                var data = session.LevelAt(i);
                Steps.Enqueue(s => Row(data.name, s.Verify(data, randomRuns)));
            }
            return Started();
        }

        /// <summary>Đo danh sách xô đang lưu của mọi màn (không ghi lại): tham lam + thông minh + ngẫu nhiên + ms,
        /// mỗi màn xong thì thêm một dòng vào Logs/balance.csv. Trả về ngay, chạy theo từng khung hình.</summary>
        public static string MeasureAll(int randomRuns = DefaultRuns)
        {
            if (!Begin(out var session)) return Report;
            Start(null, "Đo cân bằng danh sách đang lưu", false);
            BalanceCsv.Reset(BalanceCsv.MeasureFile, BalanceCsv.MeasureHeader);
            for (int i = 0; i < session.LevelCount; i++)
            {
                int index = i;
                var data = session.LevelAt(i);
                Steps.Enqueue(s => Row(data.name, MeasureLog(index, data, s.Verify(data, randomRuns))));
            }
            return Started();
        }

        /// <summary>Đo danh sách đang lưu của một màn, thêm một dòng vào Logs/balance.csv (không xoá file).</summary>
        public static string MeasureLevel(int levelIndex, int randomRuns = DefaultRuns)
        {
            if (!Begin(out var session)) return Report;
            var data = session.LevelAt(levelIndex);
            Start(null, $"Đo {data.name}", false);
            Steps.Enqueue(s => Row(data.name, MeasureLog(levelIndex, data, s.Verify(data, randomRuns))));
            return Started();
        }

        private static BucketListResult MeasureLog(int index, LevelData data, BucketListResult r)
        {
            BalanceCsv.Append(BalanceCsv.MeasureFile, BalanceCsv.MeasureLine(index, data, r));
            return r;
        }

        private static BucketListResult SearchLog(LevelData data, BucketListResult r)
        {
            BalanceCsv.Append(BalanceCsv.SearchFile, BalanceCsv.SearchLine(data, r), BalanceCsv.SearchHeader);
            return r;
        }

        /// <summary>Ghi dãy xô của một kết quả đã có (không chạy lại) nếu hợp lệ; trả về dòng báo.</summary>
        public static string Write(LevelData data, BucketListResult r)
        {
            string row = Row(r.Seed.ToString(), r);
            if (!r.Valid) return row + "Không hợp lệ → không ghi.\n";
            Undo.RecordObject(data, "Ghi danh sách xô");
            data.SetBuckets(r.Buckets);
            data.SetGeneratorSeed(r.Seed);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            return row + $"Đã ghi {r.Buckets.Count} xô (seed {r.Seed}).\n";
        }

        [MenuItem("SunnyFishing/Bucket List/Verify All Levels")]
        private static void VerifyAllMenu() => VerifyAll();

        [MenuItem("SunnyFishing/Bucket List/Verify All Levels", true)]
        private static bool VerifyAllMenuValid() => EditorApplication.isPlaying && !Busy;

        // Công cụ Editor (không phải code game) nên được tìm LevelSession trong scene đang chạy.
        public static LevelSession FindSession() =>
            EditorApplication.isPlaying ? Object.FindObjectOfType<LevelSession>() : null;

        private static bool Begin(out LevelSession session)
        {
            session = FindSession();
            if (session == null) Report = "Cần Play Mode với scene Main.";
            else if (Busy) Report = "Đang chạy " + _title + " — chờ xong.";
            return session != null && !Busy;
        }

        private static void Start(LevelData level, string title, bool sort)
        {
            (LastLevel, _title, _sort) = (level, title, sort);
            Results.Clear();
            _report = new StringBuilder(title).AppendLine().AppendLine("seed|hợp lệ|bộ sinh|tham lam|thông minh|nước (tham lam/thông minh)|ngẫu nhiên %|xô|xô ≤2|lỗi sức chứa");
            Report = "";
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static string Started()
        {
            _total = Steps.Count;
            return "Đang chạy " + _title;
        }

        private static void Tick()
        {
            var session = FindSession();
            if (session == null && Steps.Count > 0)
            {
                _report.AppendLine($"Dừng giữa chừng (thoát Play Mode), bỏ {Steps.Count} bước.");
                Steps.Clear();
            }
            if (Steps.Count > 0) _report.Append(RunStep(session, Steps.Dequeue()));
            if (Steps.Count > 0) return;
            EditorApplication.update -= Tick;
            Finish();
        }

        private static string RunStep(LevelSession session, System.Func<BucketListSearch, string> step)
        {
            bool instant = session.Config.InstantMode;
            int offset = session.SeedOffset;
            session.Config.InstantMode = true;
            session.SeedOffset = 0;
            try { return step(new BucketListSearch(session)); }
            finally
            {
                session.Config.InstantMode = instant;
                session.SeedOffset = offset;
            }
        }

        private static void Finish()
        {
            if (_sort) Results.Sort(Compare);
            foreach (var r in Results) _report.Append(Row(r.Seed.ToString(), r));
            Report = _report.ToString();
            Debug.Log($"{Tag} xong: {Report}");
        }

        // Gom kết quả để xếp hạng / hiện ở Level Editor cuối lượt, không in ngay.
        private static string Collect(BucketListResult r)
        {
            Results.Add(r);
            return "";
        }

        private static int Compare(BucketListResult a, BucketListResult b)
        {
            if (a.Valid != b.Valid) return a.Valid ? -1 : 1;
            if (a.RandomRate != b.RandomRate) return b.RandomRate.CompareTo(a.RandomRate);
            return a.SmallBuckets.CompareTo(b.SmallBuckets);
        }

        private static string Row(string key, BucketListResult r) =>
            $"{key}|{Mark(r.Valid)}|{Mark(r.GeneratorWon)}|{Mark(r.GreedyWon)}|{Mark(r.SmartWon)}|{r.GreedyMoves}/{r.SmartMoves}|" +
            $"{r.RandomRate} ({r.RandomWins}/{r.RandomRuns})|{r.Buckets.Count}|{r.SmallBuckets}|{r.CapacityError}\n";

        private static string Mark(bool ok) => ok ? "✓" : "✗";
    }
}
