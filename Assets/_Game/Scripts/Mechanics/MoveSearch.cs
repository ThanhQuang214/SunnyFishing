using System.Collections.Generic;

namespace SunnyFishing
{
    /// <summary>Chọn nước đi bằng nhìn trước 2 nước (port bestMove của engine.js). Mô phỏng bằng chính Save/Load hoàn tác,
    /// không cần bộ mô phỏng riêng. Dùng cho Gợi ý và bot test.</summary>
    public class MoveSearch
    {
        private const int SecondPlyCandidates = 5;
        private const float FirstPlyWeight = 0.3f;
        private const float SecondPlyWeight = 0.7f;

        private readonly LevelContext _ctx;
        private readonly HintFinder _hints;
        private readonly TurnResolver _turns;
        private readonly BoardEvaluator _evaluator;
        private readonly UndoStack _undo = new UndoStack();

        public MoveSearch(LevelContext ctx, HintFinder hints, TurnResolver turns)
        {
            _ctx = ctx;
            _hints = hints;
            _turns = turns;
            _evaluator = new BoardEvaluator(ctx);
        }

        public bool TryBest(out Move best)
        {
            best = default;
            var scored = ScoreAll();
            if (scored.Count == 0) return false;
            int deep = System.Math.Min(SecondPlyCandidates, scored.Count);
            for (int i = 0; i < deep; i++)
                if (scored[i].Status == LevelStatus.Playing) scored[i].Value = Blend(scored[i]);
            scored.Sort((a, b) => b.Value.CompareTo(a.Value));
            best = scored[0].Move;
            return true;
        }

        private List<Scored> ScoreAll()
        {
            var scored = new List<Scored>();
            foreach (var m in new List<Move>(_hints.CollectBotMoves()))
            {
                var status = Apply(m);
                scored.Add(new Scored { Move = m, Status = status, Value = _evaluator.Evaluate(status) });
                Revert();
            }
            scored.Sort((a, b) => b.Value.CompareTo(a.Value));
            return scored;
        }

        // Giá trị = 30% sau nước này + 70% sau nước đáp tốt nhất. Nước đáp không thử biến thể chỗ chạm (giữ bot nhanh).
        private float Blend(Scored first)
        {
            Apply(first.Move);
            float best = float.MinValue;
            foreach (var reply in new List<Move>(_hints.CollectMoves()))
            {
                float v = _evaluator.Evaluate(Apply(reply));
                Revert();
                if (v > best) best = v;
            }
            Revert();
            return best > float.MinValue ? first.Value * FirstPlyWeight + best * SecondPlyWeight : first.Value;
        }

        private LevelStatus Apply(Move move)
        {
            _undo.Push(_ctx.Level, _ctx.Boat.gameObject);
            move.Action.Do(move);
            return _turns.EndMove();
        }

        private void Revert()
        {
            _undo.Pop();
            _ctx.Board.Refresh();
        }

        private class Scored
        {
            public Move Move;
            public LevelStatus Status;
            public float Value;
        }
    }
}
