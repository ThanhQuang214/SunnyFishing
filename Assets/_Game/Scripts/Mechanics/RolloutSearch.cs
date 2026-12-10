using System.Collections.Generic;

namespace SunnyFishing
{
    /// <summary>Bot thông minh: với K nước đi điểm cao nhất, chơi tới hết màn bằng chính sách nhanh (HintFinder.TryBest)
    /// rồi chọn nước cho kết cục tốt nhất (thắng ít nước nhất). Mô phỏng bằng UndoStack như MoveSearch:
    /// một Push trước mỗi ứng viên, một Pop khôi phục cả ván thử. Chậm hơn MoveSearch nhưng thấy được hậu quả xa.</summary>
    public class RolloutSearch
    {
        private const int Candidates = 6;
        private const int PlayoutCap = 120;
        // Lớn hơn WinScore của BoardEvaluator để thắng luôn hơn mọi thế chưa kết thúc.
        private const float WinValue = 2e6f;

        private const float WinFloor = 1e6f;
        private const float LostValue = -1e8f;

        private readonly MoveSearch _greedy;
        private readonly LevelContext _ctx;
        private readonly HintFinder _hints;
        private readonly TurnResolver _turns;
        private readonly BoardEvaluator _evaluator;
        private readonly UndoStack _undo = new UndoStack();

        public RolloutSearch(LevelContext ctx, HintFinder hints, TurnResolver turns)
        {
            _ctx = ctx;
            _hints = hints;
            _turns = turns;
            _evaluator = new BoardEvaluator(ctx);
            _greedy = new MoveSearch(ctx, hints, turns);
        }

        public bool TryBest(out Move best)
        {
            best = default;
            var top = TopMoves();
            if (top.Count == 0) return false;
            bool anyWin = false;
            float bestValue = float.MinValue;
            foreach (var m in top)
            {
                float v = Rollout(m);
                anyWin |= v > WinFloor;
                if (v <= bestValue) continue;
                bestValue = v;
                best = m;
            }
            // Playout 1 lớp yếu hơn MoveSearch: không ứng viên nào thắng thì tin lựa chọn của bot tham lam.
            if (!anyWin && _greedy.TryBest(out var greedyMove)) best = greedyMove;
            return true;
        }

        private List<Move> TopMoves()
        {
            var moves = new List<Move>(_hints.CollectBotMoves());
            moves.Sort((a, b) => b.Action.Score(b).CompareTo(a.Action.Score(a)));
            if (moves.Count > Candidates) moves.RemoveRange(Candidates, moves.Count - Candidates);
            if (_greedy.TryBest(out var g) && !moves.Contains(g)) moves.Add(g);
            return moves;
        }

        private float Rollout(Move first)
        {
            _undo.Push(_ctx.Level, _ctx.Boat.gameObject);
            first.Action.Do(first);
            var status = _turns.EndMove();
            int used = 1;
            while (status == LevelStatus.Playing && used < PlayoutCap && _hints.TryBest(out var next))
            {
                next.Action.Do(next);
                status = _turns.EndMove();
                used++;
            }
            float value = PlayoutValue(status, used);
            _undo.Pop();
            _ctx.Board.Refresh();
            return value;
        }

        // Thua vẫn chấm theo tiến độ bàn cờ (thua muộn, nhiều tiến độ hơn thua sớm); luôn thấp hơn mọi thế chưa thua.
        private float PlayoutValue(LevelStatus status, int used)
        {
            if (status == LevelStatus.Won) return WinValue - used;
            float progress = _evaluator.Evaluate(LevelStatus.Playing);
            return status == LevelStatus.Lost ? LostValue + progress : progress;
        }
    }
}
