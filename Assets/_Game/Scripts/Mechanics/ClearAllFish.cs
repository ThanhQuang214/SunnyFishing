namespace SunnyFishing
{
    /// <summary>Điều kiện thắng mặc định: hết cá trên lưới và trong mọi giỏ (trên tàu lẫn hàng chờ).</summary>
    public class ClearAllFish : WinCondition
    {
        public override bool IsMet(LevelContext ctx)
        {
            if (ctx.Board.CountFishOnBoard() > 0) return false;
            for (int s = 0; s < ctx.Boat.SlotCount; s++)
            {
                var b = ctx.Boat.Get(s);
                if (b != null && b.FishLeft > 0) return false;
            }
            foreach (var q in ctx.Spawner.Queue)
                if (q.FishLeft > 0) return false;
            return true;
        }
    }
}
