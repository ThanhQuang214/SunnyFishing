using System.Collections.Generic;

namespace SunnyFishing
{
    /// <summary>Duyệt mọi PlayerAction: còn nước đi không, nước nào điểm cao nhất (gợi ý, bot).</summary>
    public class HintFinder
    {
        private readonly IReadOnlyList<PlayerAction> _actions;
        private readonly List<Move> _moves = new List<Move>();
        private readonly List<Move> _botMoves = new List<Move>();

        public HintFinder(IReadOnlyList<PlayerAction> actions) => _actions = actions;

        /// <summary>Mọi nước đi hợp lệ lúc này (danh sách dùng lại, đừng giữ).</summary>
        public List<Move> CollectMoves()
        {
            _moves.Clear();
            foreach (var a in _actions) a.CollectMoves(_moves);
            return _moves;
        }

        /// <summary>CollectMoves + các nước biến thể bot nên thử (PlayerAction.CollectVariants). Danh sách dùng lại, đừng giữ.</summary>
        public List<Move> CollectBotMoves()
        {
            _botMoves.Clear();
            foreach (var m in CollectMoves())
            {
                _botMoves.Add(m);
                m.Action.CollectVariants(m, _botMoves);
            }
            return _botMoves;
        }

        public bool HasMove()
        {
            foreach (var m in CollectMoves())
                if (m.Action.MakesProgress(m)) return true;
            return false;
        }

        /// <summary>Nước có tiến triển, điểm cao nhất (ưu tiên lấp đầy xô ngay, rồi lấy nhiều cá).</summary>
        public bool TryBest(out Move best)
        {
            best = default;
            float bestScore = float.MinValue;
            foreach (var m in CollectMoves())
            {
                if (!m.Action.MakesProgress(m)) continue;
                float s = m.Action.Score(m);
                if (s <= bestScore) continue;
                bestScore = s;
                best = m;
            }
            return bestScore > float.MinValue;
        }
    }
}
