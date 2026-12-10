using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Tìm vật cho bước hướng dẫn chỉ vào (TutorialPoint) trên màn đang chơi. Chỉ đọc trạng thái; TutorialGuide dùng.</summary>
    public class TutorialPoints
    {
        private readonly LevelSession _session;
        private readonly RectTransform _turnChip;

        public TutorialPoints(LevelSession session, RectTransform turnChip)
        {
            _session = session;
            _turnChip = turnChip;
        }

        /// <summary>null = không có vật để chỉ lúc này (bước bị bỏ qua).</summary>
        public Component Resolve(TutorialPoint point, ObstacleKind kind)
        {
            var ctx = _session.Context;
            if (ctx == null) return null;
            switch (point)
            {
                case TutorialPoint.Move:
                    if (!_session.Hints.TryBest(out var move)) return null;
                    return move.Source != null ? move.Source : move.Target;
                case TutorialPoint.Boat: return ctx.Boat;
                case TutorialPoint.WaitArea: return ctx.Boat.WaitArea;
                case TutorialPoint.Blocked: return FindBlocked(ctx);
                case TutorialPoint.Obstacle: return FindObstacle(ctx.Board, kind);
                case TutorialPoint.TurnChip: return _turnChip;
                case TutorialPoint.MoveBucket: return BucketOfBestMove(ctx);
                case TutorialPoint.PourSource: return BestPour(true, out var pour) ? pour.Source : null;
                case TutorialPoint.PourTarget: return BestPour(true, out var into) ? into.Target : null;
                case TutorialPoint.PourSea: return BestPour(false, out var sea) ? sea.Target : null;
                case TutorialPoint.FirstSlotBucket: return ctx.Boat.SlotCount > 0 ? ctx.Boat.Get(0) : null;
                case TutorialPoint.FirstSlotSchool: return SchoolForFirstSlot(ctx);
                default: return null;
            }
        }

        /// <summary>Tâm hàng dưới cùng của lưới — hàng nước viền, không có cá — để bong bóng dưới bàn không đè khay booster.</summary>
        public static Vector3 BoardBottom(Board board)
        {
            var b = board.Bounds;
            return board.WorldOf(new Vector2Int(b.xMin + b.width / 2, b.yMin));
        }

        // Nước chạm 2 lần (giỏ → xô / biển, xô mục tiêu → ô): đang chọn thì chỉ nước của vật đang chọn.
        // `intoBucket`: đổ vào xô xếp trước thả ra biển; tắt = chỉ nước thả ra biển (đích không phải xô). Rồi theo điểm gợi ý.
        private bool BestPour(bool intoBucket, out Move best)
        {
            best = default;
            float bestKey = float.MinValue;
            var selected = _session.Selected;
            foreach (var m in _session.Hints.CollectMoves())
            {
                // Selected giữ collider vừa chạm (TapInput), Source là component → so theo GameObject.
                if (m.Source == null || (selected != null && m.Source.gameObject != selected.gameObject)) continue;
                bool bucket = m.Target.GetComponent<Bucket>() != null;
                if (!intoBucket && bucket) continue;
                float key = m.Action.Score(m) + (bucket ? 1000f : 0f);
                if (key <= bestKey) continue;
                bestKey = key;
                best = m;
            }
            return bestKey > float.MinValue;
        }

        // Đàn cùng màu xô đầu tàu (xô mục tiêu), điểm gợi ý cao nhất.
        private Component SchoolForFirstSlot(LevelContext ctx)
        {
            var first = ctx.Boat.SlotCount > 0 ? ctx.Boat.Get(0) : null;
            if (first == null) return null;
            Component best = null;
            float bestScore = float.MinValue;
            foreach (var m in _session.Hints.CollectMoves())
            {
                var fish = m.Source == null ? m.Target.GetComponent<Fish>() : null;
                if (fish == null || fish.Color != first.Color || m.Action.Score(m) <= bestScore) continue;
                bestScore = m.Action.Score(m);
                best = m.Target;
            }
            return best;
        }

        // Xô đầu tiên nhận màu cá của nước tốt nhất (Boat.ReceiversFor: gần đầy trước) — cùng nước bước Move chỉ.
        private Component BucketOfBestMove(LevelContext ctx)
        {
            if (!_session.Hints.TryBest(out var move)) return null;
            var fish = move.Target.GetComponent<Fish>();
            if (fish == null) return null;
            var receivers = ctx.Boat.ReceiversFor(fish.Color);
            return receivers.Count > 0 ? receivers[0] : null;
        }

        // Vật cản loại `kind` đầu tiên trong LevelData còn trên bàn (thùng/đá: ô gốc; băng: ô cá đầu, chung ô với cá).
        private Obstacle FindObstacle(Board board, ObstacleKind kind)
        {
            foreach (var spec in _session.Level.Obstacles)
            {
                var o = spec.Kind == kind ? ObstacleAt(board, spec.Cell) : null;
                if (o != null) return o;
            }
            return null;
        }

        private static Obstacle ObstacleAt(Board board, Vector2Int cell)
        {
            foreach (var item in board.ItemsAt(cell))
                if (item.OnBoard && item.TryGetComponent(out Obstacle o)) return o;
            return null;
        }

        // Cá trong đàn không con nào ra được, gần mép thoát nhất: vật chặn trước mặt nó nằm trong vòng sáng.
        private static Fish FindBlocked(LevelContext ctx)
        {
            Fish best = null;
            int bestDistance = int.MaxValue;
            var seen = new HashSet<Fish>();
            foreach (var f in ctx.Board.Fish)
            {
                if (!f.OnBoard || seen.Contains(f)) continue;
                var school = ctx.Board.GetSchool(f);
                seen.UnionWith(school);
                if (school.Count == 0 || AnyExits(ctx, school)) continue;
                var near = NearestEdge(ctx, school, out int distance);
                if (distance < bestDistance) { best = near; bestDistance = distance; }
            }
            return best;
        }

        private static bool AnyExits(LevelContext ctx, List<Fish> school)
        {
            foreach (var f in school)
                if (ctx.Board.CanExit(f, ctx.Current.DirAt(f.Origin))) return true;
            return false;
        }

        private static Fish NearestEdge(LevelContext ctx, List<Fish> school, out int best)
        {
            Fish near = null;
            best = int.MaxValue;
            foreach (var f in school)
            {
                int d = EdgeDistance(f.Origin, ctx.Current.DirAt(f.Origin), ctx.Board.Bounds);
                if (d < best) { best = d; near = f; }
            }
            return near;
        }

        // Số ô từ cá tới mép lưới theo hướng thoát.
        private static int EdgeDistance(Vector2Int cell, Vector2Int dir, RectInt b)
        {
            if (dir.x != 0) return dir.x < 0 ? cell.x - b.xMin : b.xMax - 1 - cell.x;
            return dir.y < 0 ? cell.y - b.yMin : b.yMax - 1 - cell.y;
        }
    }
}
