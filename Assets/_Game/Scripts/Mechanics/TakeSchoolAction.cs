using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Chạm đàn cá: cá trong đàn cùng màu lần lượt ra (chỉ con có ô phía trước trống), tới khi hết chỗ trong xô cùng màu
    /// hoặc không còn con nào ra được. Chỗ = xô cùng màu + ô đợi (FishQueue, luật 16). Thiếu chỗ thì con gần ô được chạm đi trước
    /// (NearTapOrder, GAME_DESIGN luật 2).</summary>
    public class TakeSchoolAction : PlayerAction
    {
        private const float FillBonus = 100f;
        private const float UnlockWeight = 2f;
        // Cá phải nằm đợi trong ô: bot tham lam tránh chiếm ô đợi khi còn nước khác.
        private const float WaitPenalty = 50f;
        // Làm hàng đợi kẹt = thua ngay (luật 16).
        private const float StuckPenalty = 10000f;

        private readonly HashSet<BoardItem> _removed = new HashSet<BoardItem>();
        private readonly List<Fish> _taken = new List<Fish>();
        private bool _limited;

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

        // Thiếu chỗ thì chỗ chạm quyết định cá nào đi → bot thử thêm chạm ở hai đầu mép đàn, bỏ chạm ra cùng kết quả.
        // shortcut: chỉ 2 chạm thêm (thử mọi con đang thoát được làm bot chậm hơn 10 lần), đủ để bot dọn đàn từ một phía.
        public override void CollectVariants(Move move, List<Move> into)
        {
            var fish = move.Target.GetComponent<Fish>();
            var school = Ctx.Board.GetSchool(fish);
            PlanTake(fish, school);
            if (!_limited) return;
            var outcomes = new HashSet<long> { OutcomeKey() };
            foreach (var tap in FrontierEnds(school))
            {
                if (tap == fish) continue;
                PlanTake(tap, school);
                if (outcomes.Add(OutcomeKey())) into.Add(new Move(this, tap));
            }
        }

        public override bool TryBuild(Component tapped, Component selected, out Move move)
        {
            move = default;
            var fish = tapped != null ? tapped.GetComponentInParent<Fish>() : null;
            if (selected != null || fish == null) return false;
            return TryMake(fish, Ctx.Board.GetSchool(fish), out move);
        }

        // Đàn không con nào ra được, hoặc ra được mà không xô / ô đợi nào nhận màu (GAME_DESIGN luật 2) → cả đàn lắc;
        // cá bị băng phủ (đàn rỗng) → chỉ con được chạm.
        public override void Reject(Component tapped)
        {
            var fish = tapped != null ? tapped.GetComponentInParent<Fish>() : null;
            if (fish == null || !fish.OnBoard) return;
            var school = Ctx.Board.GetSchool(fish);
            _removed.Clear();
            bool accepts = Ctx.Queue.Room(Ctx.Boat, fish.Color) > 0;
            foreach (var f in school)
                if (accepts && CanExit(f)) return;
            if (school.Count == 0) fish.NotifyBlocked();
            foreach (var f in school) f.NotifyBlocked();
        }

        public override void Do(Move move)
        {
            var fish = move.Target.GetComponent<Fish>();
            PlanTake(fish, Ctx.Board.GetSchool(fish));
            Ctx.Queue.Send(Ctx.Boat, new List<Fish>(_taken), fish.Color);
        }

        // Ưu tiên lấp đầy xô ngay, rồi mở khoá nhiều cá phía sau nhất (ARCHITECTURE mục 7).
        public override float Score(Move move)
        {
            var fish = move.Target.GetComponent<Fish>();
            int n = PlanTake(fish, Ctx.Board.GetSchool(fish));
            var receivers = Ctx.Boat.ReceiversFor(fish.Color);
            bool fills = receivers.Count > 0 && n >= receivers[0].SpaceFor(fish.Color);
            bool waits = n > Ctx.Boat.SpaceFor(fish.Color);
            float stuck = Ctx.Queue.WouldStick(Ctx.Boat, fish.Color, n - Ctx.Boat.SpaceFor(fish.Color)) ? StuckPenalty : 0f;
            return n + UnlockWeight * CountUnlocked() + (fills ? FillBonus : 0f) - (waits ? WaitPenalty : 0f) - stuck;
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
            if (school.Count == 0 || Ctx.Queue.Room(Ctx.Boat, fish.Color) == 0) return false;
            foreach (var f in school)
            {
                if (!CanExit(f)) continue;
                move = new Move(this, fish);
                return true;
            }
            return false;
        }

        // Hai con đang thoát được ở hai đầu mép đàn, theo chiều vuông góc hải lưu (hàng trên cùng / dưới cùng khi hải lưu ngang).
        private List<Fish> FrontierEnds(List<Fish> school)
        {
            _removed.Clear();
            var dir = Ctx.Current.DirAt(Vector2Int.zero);
            Fish low = null, high = null;
            foreach (var f in school)
            {
                if (!CanExit(f)) continue;
                if (low == null || Lane(f, dir) < Lane(low, dir)) low = f;
                if (high == null || Lane(f, dir) > Lane(high, dir)) high = f;
            }
            var ends = new List<Fish>(2);
            if (low != null) ends.Add(low);
            if (high != null && high != low) ends.Add(high);
            return ends;
        }

        private static int Lane(Fish f, Vector2Int dir) => dir.x != 0 ? f.Origin.y : f.Origin.x;

        // Khoá không phụ thuộc thứ tự của tập cá sẽ đi (trùng khoá hiếm, chỉ làm bot bỏ sót một chạm).
        private long OutcomeKey()
        {
            long sum = 0, mix = 0;
            foreach (var f in _taken)
            {
                long h = f.Origin.x * 73856093L ^ f.Origin.y * 19349663L;
                sum += h;
                mix ^= h * 83492791L;
            }
            return sum * 31 + mix;
        }

        // Chọn cá sẽ ra (chưa đổi trạng thái): mỗi lần lấy con đang thoát được gần ô chạm nhất. Trả về số cá.
        private int PlanTake(Fish tap, List<Fish> school)
        {
            _removed.Clear();
            _taken.Clear();
            var order = new NearTapOrder(tap.Origin, Ctx.Current.DirAt(tap.Origin));
            int space = Ctx.Queue.Room(Ctx.Boat, tap.Color);
            var next = NearestExit(school, order);
            for (; space > 0 && next != null; space--, next = NearestExit(school, order))
            {
                _removed.Add(next);
                _taken.Add(next);
            }
            _limited = next != null;
            return _taken.Count;
        }

        private Fish NearestExit(List<Fish> school, NearTapOrder order)
        {
            Fish best = null;
            foreach (var f in school)
                if (!_removed.Contains(f) && CanExit(f) && (best == null || order.Compare(f, best) < 0)) best = f;
            return best;
        }

        private bool CanExit(Fish f) => Ctx.Board.CanExit(f, Ctx.Current.DirAt(f.Origin), _removed);
    }
}
