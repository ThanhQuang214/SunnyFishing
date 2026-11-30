using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Đổ xô mục tiêu (GAME_DESIGN luật 13): chạm xô đầu tàu đang giữ cá để chọn, rồi chạm một ô mục tiêu cùng màu
    /// → mỗi ô chưa sáng cùng màu nhận 1 cá (ô gần chỗ chạm trước) tới khi hết cá trong xô. Cá thả xuống lại là cá thường.</summary>
    public class PourTargetAction : PlayerAction
    {
        private const float TargetBonus = 200f;

        private readonly List<TargetCell> _cells = new List<TargetCell>();
        private readonly List<TargetCell> _order = new List<TargetCell>();

        public override void Init(LevelContext ctx)
        {
            base.Init(ctx);
            ctx.Level.GetComponentsInChildren(true, _cells);
        }

        public override bool TrySelect(Component tapped) => Holder(tapped) != null;

        public override bool TryBuild(Component tapped, Component selected, out Move move)
        {
            move = default;
            var bucket = Holder(selected);
            var cell = tapped != null ? tapped.GetComponentInParent<TargetCell>() : null;
            if (bucket == null || cell == null || cell.Lit || cell.Color != bucket.Color) return false;
            move = new Move(this, cell, bucket);
            return true;
        }

        public override void CollectMoves(List<Move> moves)
        {
            var bucket = Holder(Ctx.Boat.Get(TargetBucketSlot.Slot));
            if (bucket == null) return;
            foreach (var c in _cells)
                if (!c.Lit && c.Color == bucket.Color)
                {
                    moves.Add(new Move(this, c, bucket));
                    return;
                }
        }

        public override void Do(Move move)
        {
            var bucket = move.Source.GetComponent<TargetBucket>();
            SortFrom(move.Target.GetComponent<TargetCell>(), bucket.Color);
            foreach (var c in _order)
            {
                if (!bucket.HasFish) break;
                if (Ctx.Board.IsFree(c.Origin)) Ctx.Board.Drop(bucket.Release(), c.Origin);
            }
            Ctx.Board.Refresh();
        }

        public override float Score(Move move)
        {
            var bucket = move.Source.GetComponent<TargetBucket>();
            return TargetBonus * Mathf.Min(bucket.Count, bucket.Unlit);
        }

        // Xô mục tiêu đang ở chỗ đầu tàu và còn cá.
        private TargetBucket Holder(Component c)
        {
            var b = c != null ? c.GetComponentInParent<TargetBucket>() : null;
            return b != null && b.HasFish && Ctx.Boat.Get(TargetBucketSlot.Slot) == b ? b : null;
        }

        private void SortFrom(TargetCell start, FishColor color)
        {
            _order.Clear();
            foreach (var c in _cells)
                if (!c.Lit && c.Color == color) _order.Add(c);
            _order.Sort((a, b) => (a.Origin - start.Origin).sqrMagnitude.CompareTo((b.Origin - start.Origin).sqrMagnitude));
        }
    }
}
