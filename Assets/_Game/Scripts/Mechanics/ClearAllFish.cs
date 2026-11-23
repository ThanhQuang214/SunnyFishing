namespace SunnyFishing
{
    /// <summary>Điều kiện thắng mặc định: hết cá trên lưới và trong mọi giỏ (trên tàu lẫn hàng chờ).</summary>
    public class ClearAllFish : WinCondition
    {
        public override bool IsMet(LevelContext ctx) => ctx.CountFishLeft() == 0;
    }
}
