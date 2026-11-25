namespace SunnyFishing
{
    public enum LevelStatus { Playing, Won, Lost }

    /// <summary>Sau mỗi nước: cất xô đầy, trừ bộ đếm vật cản, xoay hải lưu, nạp xô, lưới an toàn, tính thắng/thua.</summary>
    public class TurnResolver
    {
        private const int SettleGuard = 10;

        private readonly LevelContext _ctx;
        private readonly HintFinder _hints;

        public TurnResolver(LevelContext ctx, HintFinder hints)
        {
            _ctx = ctx;
            _hints = hints;
        }

        /// <summary>Gọi khi mở màn (sau khi nạp xô lần đầu).</summary>
        public LevelStatus Begin()
        {
            Settle();
            return Status();
        }

        /// <summary>Gọi ngay sau mỗi nước đi. `countTurn` = false: booster không tính lượt (không trừ lượt xoay).</summary>
        public LevelStatus EndMove(bool countTurn = true)
        {
            if (_ctx.Combo != null) _ctx.Combo.Record(CountFilled());
            int filled = ClearDoneBuckets();
            for (int i = 0; i < filled; i++) _ctx.Board.NotifyBucketFilled();
            if (countTurn) _ctx.Current.EndTurn();
            _ctx.Board.Refresh();
            _ctx.Spawner.Refill();
            Settle();
            return Status();
        }

        private int CountFilled()
        {
            int filled = 0;
            for (int s = 0; s < _ctx.Boat.SlotCount; s++)
            {
                var b = _ctx.Boat.Get(s);
                if (b != null && b.IsDone && b.CountsAsFilled) filled++;
            }
            return filled;
        }

        private int ClearDoneBuckets()
        {
            int filled = 0;
            for (int s = 0; s < _ctx.Boat.SlotCount; s++)
            {
                var b = _ctx.Boat.Get(s);
                if (b == null || !b.IsDone) continue;
                if (b.CountsAsFilled) filled++;
                _ctx.Boat.Clear(s);
            }
            return filled;
        }

        // Lưới an toàn (GAME_DESIGN luật 8).
        private void Settle()
        {
            for (int guard = 0; guard < SettleGuard; guard++)
            {
                if (IsWon() || _hints.HasMove()) return;
                if (_ctx.Current.TryRotateEarly())
                {
                    _ctx.Spawner.Refill();
                    continue;
                }
                if (!TryWeaken()) return;
                _ctx.Board.Refresh();
                _ctx.Spawner.Refill();
            }
        }

        private bool TryWeaken()
        {
            if (AnyFishCanExit() && !_ctx.Boat.HasEmptySlot()) return false;
            return _ctx.Board.WeakenAll();
        }

        private bool AnyFishCanExit()
        {
            foreach (var f in _ctx.Board.Fish)
                if (_ctx.Board.CanExit(f, _ctx.Current.DirAt(f.Origin))) return true;
            return false;
        }

        private bool IsWon() => _ctx.WinCondition.IsMet(_ctx);

        private LevelStatus Status()
        {
            if (IsWon()) return LevelStatus.Won;
            return _hints.HasMove() ? LevelStatus.Playing : LevelStatus.Lost;
        }
    }
}
