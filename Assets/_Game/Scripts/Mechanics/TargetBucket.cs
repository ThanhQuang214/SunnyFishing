using System.Collections.Generic;

namespace SunnyFishing
{
    /// <summary>Xô mục tiêu (GAME_DESIGN luật 13) ở chỗ đầu tàu màn có ô mục tiêu: màu = màu ô, sức chứa = số ô màu đó,
    /// đầy dần theo số ô đã sáng — không nhận cá. Đầy → rời tàu (chỉ hiệu ứng "Đầy!", không trừ vật cản, không tính combo).</summary>
    public class TargetBucket : Bucket
    {
        private readonly List<TargetCell> _cells = new List<TargetCell>();

        public override int SpaceFor(FishColor color) => 0;

        public override bool CountsAsFilled => false;

        public override int Demand => 0;

        /// <summary>Nghe mọi ô mục tiêu của màn (BucketSpawner gọi một lần khi sinh màn).</summary>
        public void Bind(IReadOnlyList<TargetCell> cells)
        {
            foreach (var c in cells)
            {
                _cells.Add(c);
                c.LitUp += () => OnLit(c);
            }
        }

        /// <summary>Thành xô của màu `color`, đếm sẵn số ô đã sáng. Sai nếu màu đó đã sáng hết (bỏ qua, sang màu kế).</summary>
        public bool SetupFor(FishColor color)
        {
            int total = 0, lit = 0;
            foreach (var c in _cells)
            {
                if (c.Color != color) continue;
                total++;
                if (c.Lit) lit++;
            }
            Setup(color, total);
            SetCount(lit);
            return lit < total;
        }

        // Chỉ xô đang ở trên tàu mới đếm; ô màu khác sáng trước thì xô màu đó đếm sẵn khi lên tàu.
        private void OnLit(TargetCell cell)
        {
            if (cell.Color == Color && gameObject.activeInHierarchy && Count < Capacity) Receive(1);
        }
    }
}
