using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Chạm đàn cá: cả đàn cùng màu ra theo lớp ngoài trước, tới khi hết chỗ trong xô cùng màu hoặc bị chặn.</summary>
    public class TakeSchoolAction : PlayerAction
    {
        private const float FillBonus = 100f;
        private const float UnlockWeight = 2f;

        private readonly HashSet<BoardItem> _removed = new HashSet<BoardItem>();
        private readonly List<Fish> _taken = new List<Fish>();

        public override void CollectMoves(List<Move> moves)
        {
            var seen = new HashSet<Fish>();
            foreach (var f in Ctx.Board.Fish)
            {
                if (!f.OnBoard || seen.Contains(f)) continue;
                var school = Ctx.Board.GetSchool(f);
                seen.UnionWith(school);
                if (TryMake(f, school, out var move)) moves.Add(move);
            }
        }

        public override bool TryBuild(Component tapped, Component selected, out Move move)
        {
            move = default;
            var fish = tapped != null ? tapped.GetComponentInParent<Fish>() : null;
            if (selected != null || fish == null) return false;
            return TryMake(fish, Ctx.Board.GetSchool(fish), out move);
        }

        public override void Do(Move move)
        {
            var fish = move.Target.GetComponent<Fish>();
            PlanTake(fish);
            Deliver(new List<Fish>(_taken), fish.Color);
        }

        // Ưu tiên lấp đầy xô ngay, rồi mở khoá nhiều cá phía sau nhất (ARCHITECTURE mục 7).
        public override float Score(Move move)
        {
            var fish = move.Target.GetComponent<Fish>();
            int n = PlanTake(fish);
            var receivers = Ctx.Boat.ReceiversFor(fish.Color);
            bool fills = receivers.Count > 0 && n >= receivers[0].SpaceFor(fish.Color);
            return n + UnlockWeight * CountUnlocked() + (fills ? FillBonus : 0f);
        }

        // Số cá (không bị lấy) đứng ngay sau một ô vừa trống: lượt sau có thể thoát.
        private int CountUnlocked()
        {
            int unlocked = 0;
            foreach (var f in _taken)
            {
                var behind = Ctx.Board.FishAt(f.Origin - Ctx.Current.DirAt(f.Origin));
                if (behind != null && !_removed.Contains(behind)) unlocked++;
            }
            return unlocked;
        }

        private bool TryMake(Fish fish, List<Fish> school, out Move move)
        {
            move = default;
            if (school.Count == 0 || Ctx.Boat.SpaceFor(fish.Color) == 0) return false;
            foreach (var f in school)
            {
                if (!CanExit(f)) continue;
                move = new Move(this, fish);
                return true;
            }
            return false;
        }

        // Chọn cá sẽ ra (chưa đổi trạng thái): từng lớp thoát được, ô gần mép thoát trước.
        private int PlanTake(Fish fish)
        {
            _removed.Clear();
            _taken.Clear();
            var school = Ctx.Board.GetSchool(fish);
            int space = Ctx.Boat.SpaceFor(fish.Color);
            while (space > 0)
            {
                var layer = ExitLayer(school);
                if (layer.Count == 0) break;
                space = TakeLayer(layer, space);
            }
            return _taken.Count;
        }

        private List<Fish> ExitLayer(List<Fish> school)
        {
            var layer = new List<Fish>();
            foreach (var f in school)
                if (!_removed.Contains(f) && CanExit(f)) layer.Add(f);
            var dir = Ctx.Current.DirAt(Vector2Int.zero);
            layer.Sort((a, b) => Directions.FrontKey(a.Origin, dir).CompareTo(Directions.FrontKey(b.Origin, dir)));
            return layer;
        }

        private int TakeLayer(List<Fish> layer, int space)
        {
            foreach (var f in layer)
            {
                if (space == 0) break;
                _removed.Add(f);
                _taken.Add(f);
                space--;
            }
            return space;
        }

        private bool CanExit(Fish f) => Ctx.Board.CanExit(f, Ctx.Current.DirAt(f.Origin), _removed);

        // Xô gần đầy nhận trước.
        private void Deliver(List<Fish> taken, FishColor color)
        {
            int k = 0;
            foreach (var bucket in Ctx.Boat.ReceiversFor(color))
            {
                int n = Mathf.Min(bucket.SpaceFor(color), taken.Count - k);
                for (int i = 0; i < n; i++) taken[k + i].Take(bucket);
                k += n;
                if (n > 0) bucket.Receive(n);
            }
        }
    }
}
