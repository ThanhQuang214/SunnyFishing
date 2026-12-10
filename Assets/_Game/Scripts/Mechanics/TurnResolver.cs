namespace SunnyFishing
{
    public enum LevelStatus { Playing, Won, Lost }

    /// <summary>Sau mỗi nước: cất xô đầy, trừ bộ đếm vật cản, xoay hải lưu, nạp xô, lưới an toàn, tính thắng/thua.</summary>
    public class TurnResolver
    {
        private const int SettleGuard = 10;
        // Xô đầy → xô mới lên → cá đợi lên xô → đầy tiếp: tối đa bấy nhiêu vòng mỗi nước.
        private const int CascadeGuard = 8;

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
            bool recorded = false;
            for (int i = 0; i < CascadeGuard; i++)
            {
                _ctx.Queue.Flush(_ctx.Boat);
                if (!recorded && CountFilled() > 0) recorded = RecordCombo();
                int filled = ClearDoneBuckets();
                for (int n = 0; n < filled; n++) _ctx.Board.NotifyBucketFilled();
                if (i == 0 && countTurn) _ctx.Current.EndTurn();
                _ctx.Board.Refresh();
                _ctx.Spawner.Refill();
                // Xô mới lên tàu dù không xô nào đầy (chỗ trống, xô mục tiêu): cá đợi cùng màu lên ngay, rồi vòng sau cất xô đầy.
                if (filled == 0 && !_ctx.Queue.Flush(_ctx.Boat)) break;
            }
            if (!recorded && _ctx.Combo != null) _ctx.Combo.Record(0);
            Settle();
            return Status();
        }

        // Combo ghi trước khi xô đầy đầu tiên rời tàu (hình xô rời tàu đọc mức mới); các xô đầy tiếp trong cùng nước chung một lần.
        private bool RecordCombo()
        {
            if (_ctx.Combo != null) _ctx.Combo.Record(CountFilled());
            return true;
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
                if (_ctx.Queue.IsStuck(_ctx.Boat)) return;
                if (IsWon() || _hints.HasMove()) return;
                if (_ctx.Current.TryRotateEarly())
                {
                    Refill();
                    continue;
                }
                if (!TryWeaken()) return;
                _ctx.Board.Refresh();
                Refill();
            }
        }

        // Xô mới lên tàu thì cá đang đợi cùng màu lên xô ngay.
        private void Refill()
        {
            _ctx.Spawner.Refill();
            _ctx.Queue.Flush(_ctx.Boat);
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

        private bool IsWon() => _ctx.WinCondition.IsMet(_ctx) && _ctx.Queue.IsEmpty;

        private LevelStatus Status()
        {
            if (IsWon()) return LevelStatus.Won;
            if (_ctx.Queue.IsStuck(_ctx.Boat)) return LevelStatus.Lost; // luật 16: kẹt là thua ngay
            return _hints.HasMove() ? LevelStatus.Playing : LevelStatus.Lost;
        }
    }
}
