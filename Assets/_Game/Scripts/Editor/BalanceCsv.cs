using System.Globalization;
using System.IO;
using UnityEngine;

namespace SunnyFishing.Editor
{
    /// <summary>Ghi CSV cân bằng của BucketListTool vào Logs/ (thư mục gốc dự án) — để đọc ngoài Unity mà không phải dán Console.</summary>
    public static class BalanceCsv
    {
        public const string MeasureHeader = "level,name,slots,capacity,greedy,greedyMoves,smart,smartMoves,randomWins,randomRuns,ms,boatSlots,fish";
        public const string SearchHeader = "level,seed,slots,capacity,generatorWon,greedy,smart,randomWins,randomRuns,buckets,smallBuckets,ms";
        public const string MeasureFile = "balance.csv";
        public const string SearchFile = "balance_search.csv";

        /// <summary>Tạo lại file với dòng tiêu đề (đo mới ghi đè đo cũ).</summary>
        public static void Reset(string file, string header)
        {
            File.WriteAllText(PathOf(file), header + "\n");
        }

        /// <summary>Thêm một dòng; file chưa có thì ghi tiêu đề trước.</summary>
        public static void Append(string file, string line, string header = null)
        {
            string path = PathOf(file);
            if (header != null && !File.Exists(path)) File.WriteAllText(path, header + "\n");
            File.AppendAllText(path, line + "\n");
        }

        public static string MeasureLine(int index, LevelData data, BucketListResult r)
        {
            var session = BucketListTool.FindSession();
            int fish = 0;
            foreach (var b in r.Buckets) fish += b.Capacity;
            return string.Join(",", index + 1, data.name, data.WaitSlots, data.WaitCapacity,
                Yes(r.GreedyWon), r.GreedyMoves, Yes(r.SmartWon), r.SmartMoves, r.RandomWins, r.RandomRuns, r.Ms,
                session.Context.Boat.SlotCount, fish);
        }

        public static string SearchLine(LevelData data, BucketListResult r) =>
            string.Join(",", data.name, r.Seed, data.WaitSlots, data.WaitCapacity, Yes(r.GeneratorWon), Yes(r.GreedyWon), Yes(r.SmartWon),
                r.RandomWins, r.RandomRuns, r.Buckets.Count, r.SmallBuckets, r.Ms.ToString(CultureInfo.InvariantCulture));

        private static int Yes(bool ok) => ok ? 1 : 0;

        private static string PathOf(string file)
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, file);
        }
    }
}
