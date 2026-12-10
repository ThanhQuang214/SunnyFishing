using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Chấm điểm một trạng thái màn cho bot/gợi ý (port evaluate của engine.js). Cao hơn = gần thắng hơn.</summary>
    public class BoardEvaluator
    {
        private const float WinScore = 1e6f;
        private const float FishLeftWeight = 2f;
        private const float EmptySlotBonus = 6f;
        private const float BasketFishWeight = 0.5f;
        private const float ReachableWeight = 1.5f;
        private const float StuckWeight = 3f;
        private const float CounterWeight = 1.2f;
        // Ô mục tiêu chưa sáng (luật 13): nặng hơn 5 cá thêm trên bàn để bot chịu thả giỏ ra biển.
        private const float GoalWeight = 20f;

        private readonly LevelContext _ctx;
        private readonly Dictionary<FishColor, int> _available = new Dictionary<FishColor, int>();

        public BoardEvaluator(LevelContext ctx) => _ctx = ctx;

        public float Evaluate(LevelStatus status)
        {
            if (status == LevelStatus.Won) return WinScore;
            if (status == LevelStatus.Lost) return -WinScore;
            _available.Clear();
            float score = -FishLeftWeight * FishLeft();
            for (int s = 0; s < _ctx.Boat.SlotCount; s++)
                score += SlotScore(_ctx.Boat.Get(s));
            foreach (var item in _ctx.Board.Items)
                score -= CounterWeight * item.CounterLeft + (item.GoalPending ? GoalWeight : 0f);
            return score;
        }

        private int FishLeft()
        {
            int left = _ctx.Board.CountFishOnBoard();
            for (int s = 0; s < _ctx.Boat.SlotCount; s++)
                left += _ctx.Boat.Get(s) != null ? _ctx.Boat.Get(s).FishLeft : 0;
            left += _ctx.Queue.FishCount;
            foreach (var q in _ctx.Spawner.Queue)
                left += q.FishLeft;
            return left;
        }

        // Chỗ trống tốt; giỏ còn cá chiếm chỗ; xô cần cá chưa lấy được thì bị phạt nặng.
        private float SlotScore(Bucket b)
        {
            if (b == null) return EmptySlotBonus;
            if (b.FishLeft > 0) return -BasketFishWeight * b.FishLeft;
            if (b.Demand <= 0 || b.Color == null) return 0f;
            if (!_available.TryGetValue(b.Color, out var av)) av = _ctx.Supply.Availability(b.Color);
            int ok = Mathf.Min(b.Demand, av);
            _available[b.Color] = av - ok;
            return ReachableWeight * ok - StuckWeight * (b.Demand - ok);
        }
    }
}
