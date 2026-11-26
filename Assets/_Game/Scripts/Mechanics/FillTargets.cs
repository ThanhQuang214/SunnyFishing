namespace SunnyFishing
{
    /// <summary>Điều kiện thắng của LV_Base: hết cá (ClearAllFish) và không còn mục tiêu dở (ô mục tiêu chưa sáng).
    /// Màn không có ô mục tiêu = như ClearAllFish.</summary>
    public class FillTargets : ClearAllFish
    {
        public override bool IsMet(LevelContext ctx) => base.IsMet(ctx) && !ctx.Board.AnyGoalPending();
    }
}
