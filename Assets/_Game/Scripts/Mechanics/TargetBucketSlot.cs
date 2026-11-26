using System.Collections.Generic;

namespace SunnyFishing
{
    /// <summary>Giữ chỗ đầu tàu (slot 0) cho xô mục tiêu ở màn có ô mục tiêu (GAME_DESIGN luật 13): lần lượt từng màu theo thứ tự
    /// ô trong LevelData, màu đã sáng hết thì bỏ qua; hết màu → slot 0 thành chỗ thường. BucketSpawner dùng.</summary>
    public class TargetBucketSlot
    {
        public const int Slot = 0;

        private readonly List<FishColor> _colors = new List<FishColor>();
        private readonly TargetBucket _bucket;
        private readonly Boat _boat;

        public TargetBucketSlot(TargetBucket bucket, Boat boat, IReadOnlyList<TargetCell> cells)
        {
            _bucket = bucket;
            _boat = boat;
            bucket.Bind(cells);
            foreach (var c in cells)
                if (c.Color != null && !_colors.Contains(c.Color)) _colors.Add(c.Color);
        }

        /// <summary>Chỉ số màu kế tiếp sẽ lên tàu (lưu/khôi phục khi hoàn tác).</summary>
        public int Next { get; set; }

        /// <summary>Slot 0 trống → đưa xô của màu kế tiếp còn ô chưa sáng lên. Sai nếu đã hết màu.</summary>
        public bool TryPlace()
        {
            while (Next < _colors.Count)
            {
                if (!_bucket.SetupFor(_colors[Next++])) continue;
                _boat.Place(Slot, _bucket);
                return true;
            }
            return false;
        }
    }
}
