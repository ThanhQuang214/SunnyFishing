using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Chạm giỏ rồi chạm xô cùng màu (đổ vào) hoặc một đàn cùng màu đang thoát được (thả ra biển, bán kính 2).</summary>
    public class PourBasketAction : PlayerAction
    {
        private const float FillBonus = 100f;
        private const float SeaScore = 1f;
        private const float EmptyBonus = 150f;
        private const float TargetBonus = 200f;

        private SeaPlacement _sea;

        public override void Init(LevelContext ctx)
        {
            base.Init(ctx);
            _sea = new SeaPlacement(ctx.Board);
        }

        public override bool TrySelect(Component tapped)
        {
            var basket = tapped != null ? tapped.GetComponentInParent<Basket>() : null;
            return basket != null && basket.FishCount > 0 && IsOnBoat(basket);
        }

        public override bool TryBuild(Component tapped, Component selected, out Move move)
        {
            move = default;
            var basket = selected != null ? selected.GetComponentInParent<Basket>() : null;
            if (basket == null || tapped == null) return false;
            var bucket = tapped.GetComponentInParent<Bucket>();
            if (bucket != null && bucket.SpaceFor(basket.Color) > 0)
            {
                move = new Move(this, bucket, basket);
                return true;
            }
            var fish = tapped.GetComponentInParent<Fish>();
            if (fish == null || fish.Color != basket.Color || !CanSeaPour(fish)) return false;
            move = new Move(this, fish, basket);
            return true;
        }

        public override void CollectMoves(List<Move> moves)
        {
            for (int s = 0; s < Ctx.Boat.SlotCount; s++)
            {
                var slot = Ctx.Boat.Get(s);
                var basket = slot != null ? slot.GetComponent<Basket>() : null;
                if (basket == null || basket.FishCount <= 0) continue;
                AddBucketMoves(basket, moves);
                AddSeaMoves(basket, moves);
            }
        }

        public override void Do(Move move)
        {
            var basket = move.Source.GetComponent<Basket>();
            var bucket = move.Target.GetComponent<Bucket>();
            if (bucket != null) PourToBucket(basket, bucket);
            else PourToSea(basket, move.Target.GetComponent<Fish>());
        }

        public override bool MakesProgress(Move move) =>
            move.Target.GetComponent<Bucket>() != null || move.Source.GetComponent<Basket>().SeaOnly || TargetsLitBy(move) > 0;

        // Làm trống giỏ giải phóng một chỗ trên tàu → ưu tiên hơn cả lấp đầy xô.
        public override float Score(Move move)
        {
            var basket = move.Source.GetComponent<Basket>();
            var bucket = move.Target.GetComponent<Bucket>();
            if (bucket == null) return SeaScore + (SeaCellsFor(move) >= basket.FishCount ? EmptyBonus : 0f) + TargetBonus * _sea.PreferredCount;
            int space = bucket.SpaceFor(basket.Color);
            int n = Mathf.Min(space, basket.FishCount);
            return n + (n >= space ? FillBonus : 0f) + (n >= basket.FishCount ? EmptyBonus : 0f);
        }

        private int SeaCellsFor(Move move)
        {
            var basket = move.Source.GetComponent<Basket>();
            return _sea.FreeCellsNear(Ctx.Board.GetSchool(move.Target.GetComponent<Fish>()), basket.FishCount, basket.Color).Count;
        }

        // Số ô mục tiêu nước thả ra biển này làm sáng (GAME_DESIGN luật 13).
        private int TargetsLitBy(Move move)
        {
            if (move.Target.GetComponent<Fish>() == null) return 0;
            SeaCellsFor(move);
            return _sea.PreferredCount;
        }

        private bool IsOnBoat(Bucket b)
        {
            for (int s = 0; s < Ctx.Boat.SlotCount; s++)
                if (Ctx.Boat.Get(s) == b) return true;
            return false;
        }

        private void AddBucketMoves(Basket basket, List<Move> moves)
        {
            for (int s = 0; s < Ctx.Boat.SlotCount; s++)
            {
                var b = Ctx.Boat.Get(s);
                if (b != null && b.SpaceFor(basket.Color) > 0) moves.Add(new Move(this, b, basket));
            }
        }

        private void AddSeaMoves(Basket basket, List<Move> moves)
        {
            var seen = new HashSet<Fish>();
            foreach (var f in Ctx.Board.Fish)
            {
                if (!f.OnBoard || f.Color != basket.Color || seen.Contains(f)) continue;
                var school = Ctx.Board.GetSchool(f);
                seen.UnionWith(school);
                var exit = FirstExit(school);
                if (exit != null && _sea.FreeCellsNear(school, 1, basket.Color).Count > 0) moves.Add(new Move(this, exit, basket));
            }
        }

        private bool CanSeaPour(Fish fish)
        {
            var school = Ctx.Board.GetSchool(fish);
            return FirstExit(school) != null && _sea.FreeCellsNear(school, 1, fish.Color).Count > 0;
        }

        private Fish FirstExit(List<Fish> school)
        {
            foreach (var f in school)
                if (Ctx.Board.CanExit(f, Ctx.Current.DirAt(f.Origin))) return f;
            return null;
        }

        private static void PourToBucket(Basket basket, Bucket bucket)
        {
            int n = Mathf.Min(bucket.SpaceFor(basket.Color), basket.FishCount);
            for (int i = 0; i < n; i++) bucket.Keep(basket.ReleaseFish());
            bucket.Receive(n);
        }

        private void PourToSea(Basket basket, Fish target)
        {
            var cells = _sea.FreeCellsNear(Ctx.Board.GetSchool(target), basket.FishCount, basket.Color);
            foreach (var cell in cells)
                Ctx.Board.Drop(basket.ReleaseFish(), cell);
            Ctx.Board.Refresh();
        }
    }
}
