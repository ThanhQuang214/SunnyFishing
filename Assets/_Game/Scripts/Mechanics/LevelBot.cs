using System.Collections.Generic;

namespace SunnyFishing
{
    /// <summary>Bot chơi tự động trên LevelSession: tham lam (MoveSearch, nhìn trước 2 nước) và ngẫu nhiên
    /// (chọn đều trong các nước có tiến triển). Dùng cho PlayMode test và công cụ tạo danh sách xô.</summary>
    public static class LevelBot
    {
        public const int MaxMoves = 600;

        /// <summary>Chơi màn đang mở tới khi hết màn; trả về số nước đã đi.</summary>
        public static int PlayGreedy(LevelSession session)
        {
            int moves = 0;
            while (session.Status == LevelStatus.Playing && moves < MaxMoves && session.Search.TryBest(out var move))
            {
                session.Perform(move);
                moves++;
            }
            return moves;
        }

        /// <summary>Chơi bằng RolloutSearch (thử chơi tới cuối màn); trả về số nước đã đi.</summary>
        public static int PlaySmart(LevelSession session)
        {
            var search = new RolloutSearch(session.Context, session.Hints, new TurnResolver(session.Context, session.Hints));
            int moves = 0;
            while (session.Status == LevelStatus.Playing && moves < MaxMoves && search.TryBest(out var move))
            {
                session.Perform(move);
                moves++;
            }
            return moves;
        }

        /// <summary>Chơi ngẫu nhiên màn đang mở; true nếu thắng.</summary>
        public static bool PlayRandom(LevelSession session, System.Random rng)
        {
            var progress = new List<Move>();
            for (int i = 0; i < MaxMoves && session.Status == LevelStatus.Playing; i++)
            {
                CollectProgress(session, progress);
                if (progress.Count == 0) break;
                session.Perform(progress[rng.Next(progress.Count)]);
            }
            return session.Status == LevelStatus.Won;
        }

        private static void CollectProgress(LevelSession session, List<Move> into)
        {
            into.Clear();
            foreach (var m in session.Hints.CollectBotMoves())
                if (m.Action.MakesProgress(m)) into.Add(m);
        }
    }
}
