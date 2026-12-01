using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>"Tiếp tục" khi thua (GAME_DESIGN luật 12): lấp đầy mọi xô cá trên tàu bằng cá cùng màu ở bất kỳ đâu trên bàn
    /// (kể cả bị chặn, bị băng phủ — băng tan), cá gần mép thoát trước. Không đụng giỏ (SpaceFor = 0) và xô mục tiêu.
    /// Không nằm trên khay: Wallet trả xu rồi gọi qua LevelSession.UseSpecial.</summary>
    public class ReviveBooster : Booster
    {
        private readonly List<FishColor> _colors = new List<FishColor>();
        private readonly List<Fish> _pick = new List<Fish>();

        public override bool NeedsTarget => false;

        public override bool HasTarget()
        {
            if (Ctx == null) return false;
            CollectColors();
            foreach (var c in _colors)
                if (CollectFish(c) > 0) return true;
            return false;
        }

        public override bool IsTarget(Component tapped, Vector2Int cell) => true;

        public override void Apply(Component tapped, Vector2Int cell)
        {
            CollectColors();
            foreach (var c in _colors) Fill(c);
        }

        // Màu của các xô cá thường trên tàu còn chỗ (bỏ giỏ và xô mục tiêu).
        private void CollectColors()
        {
            _colors.Clear();
            for (int s = 0; s < Ctx.Boat.SlotCount; s++)
            {
                var b = Ctx.Boat.Get(s);
                if (b == null || b is TargetBucket || b.Color == null || b.SpaceFor(b.Color) <= 0) continue;
                if (!_colors.Contains(b.Color)) _colors.Add(b.Color);
            }
        }

        private int CollectFish(FishColor color)
        {
            _pick.Clear();
            foreach (var f in Ctx.Board.Fish)
                if (f.OnBoard && f.Color == color) _pick.Add(f);
            return _pick.Count;
        }

        private void Fill(FishColor color)
        {
            CollectFish(color);
            var dir = Ctx.Current.DirAt(Vector2Int.zero);
            _pick.Sort((a, b) => Directions.FrontKey(a.Origin, dir).CompareTo(Directions.FrontKey(b.Origin, dir)));
            var taken = _pick.GetRange(0, Mathf.Min(SpaceFor(color), _pick.Count));
            foreach (var f in taken) MeltIceOver(f);
            Ctx.Board.Refresh();
            DeliverToFishBuckets(taken, color);
        }

        // Chỗ trống của các xô cá thường (bỏ xô mục tiêu).
        private int SpaceFor(FishColor color)
        {
            int space = 0;
            for (int s = 0; s < Ctx.Boat.SlotCount; s++)
            {
                var b = Ctx.Boat.Get(s);
                if (b != null && !(b is TargetBucket)) space += b.SpaceFor(color);
            }
            return space;
        }

        private void DeliverToFishBuckets(List<Fish> fish, FishColor color)
        {
            int k = 0;
            for (int s = 0; s < Ctx.Boat.SlotCount && k < fish.Count; s++)
            {
                var b = Ctx.Boat.Get(s);
                if (b == null || b is TargetBucket) continue;
                int n = Mathf.Min(b.SpaceFor(color), fish.Count - k);
                for (int i = 0; i < n; i++) fish[k + i].Take(b);
                if (n > 0) b.Receive(n);
                k += n;
            }
        }

        private void MeltIceOver(Fish fish)
        {
            foreach (var item in Ctx.Board.ItemsAt(fish.Origin))
                if (item.OnBoard && item.LocksFish(fish) && item is Obstacle o) o.ForceBreak();
        }
    }
}
