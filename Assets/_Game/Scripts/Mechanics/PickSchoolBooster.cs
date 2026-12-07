using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Chọn cá: chạm một đàn bất kỳ (kể cả bị chặn, ngược hải lưu, bị băng phủ) → cá bay lên xô cùng màu / vào ô đợi tới khi hết chỗ (xô + ô đợi, luật 16; ô đợi kẹt thì chỉ tính xô),
    /// thiếu chỗ thì con gần ô được chạm đi trước.
    /// Băng phủ cá được lấy tự tan. Tính là một nước (xô đầy trừ bộ đếm vật cản như thường).</summary>
    public class PickSchoolBooster : Booster
    {
        private readonly List<Fish> _school = new List<Fish>();
        private readonly HashSet<Fish> _seen = new HashSet<Fish>();
        private readonly Queue<Fish> _queue = new Queue<Fish>();

        public override bool CountsAsTurn => true;

        public override bool HasTarget()
        {
            if (Ctx == null) return false;
            foreach (var f in Ctx.Board.Fish)
                if (f.OnBoard && Ctx.Queue.Room(Ctx.Boat, f.Color) > 0) return true;
            return false;
        }

        public override bool IsTarget(Component tapped, Vector2Int cell)
        {
            var fish = Find(tapped, cell);
            return fish != null && Ctx.Queue.Room(Ctx.Boat, fish.Color) > 0;
        }

        public override void Apply(Component tapped, Vector2Int cell)
        {
            var fish = Find(tapped, cell);
            var taken = PickNearestExit(fish, Ctx.Queue.Room(Ctx.Boat, fish.Color));
            foreach (var f in taken) MeltIceOver(f);
            Ctx.Board.Refresh();
            Ctx.Queue.Send(Ctx.Boat, taken, fish.Color);
        }

        private Fish Find(Component tapped, Vector2Int cell)
        {
            var fish = tapped != null ? tapped.GetComponentInParent<Fish>() : null;
            if (fish != null && fish.OnBoard) return fish;
            return Ctx.Board.FishAt(cell);
        }

        // Cả đàn cùng màu liền nhau, tính cả cá bị băng khoá (Board.GetSchool bỏ qua cá bị khoá).
        private void CollectSchool(Fish start)
        {
            _school.Clear();
            _seen.Clear();
            _queue.Clear();
            _seen.Add(start);
            _queue.Enqueue(start);
            while (_queue.Count > 0)
            {
                var f = _queue.Dequeue();
                _school.Add(f);
                foreach (var d in Directions.Neighbours)
                {
                    var n = Ctx.Board.FishAt(f.Origin + d);
                    if (n == null || n.Color != f.Color || !_seen.Add(n)) continue;
                    _queue.Enqueue(n);
                }
            }
        }

        // Thiếu chỗ thì lấy cá gần ô được chạm trước, cùng thứ tự với chạm đàn cá thường (NearTapOrder).
        private List<Fish> PickNearestExit(Fish start, int space)
        {
            CollectSchool(start);
            _school.Sort(new NearTapOrder(start.Origin, Ctx.Current.DirAt(start.Origin)));
            int n = Mathf.Min(space, _school.Count);
            return _school.GetRange(0, n);
        }

        private void MeltIceOver(Fish fish)
        {
            foreach (var item in Ctx.Board.ItemsAt(fish.Origin))
                if (item.OnBoard && item.LocksFish(fish) && item is Obstacle o) o.ForceBreak();
        }
    }
}
