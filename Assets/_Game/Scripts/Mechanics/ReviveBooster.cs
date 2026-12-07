using UnityEngine;

namespace SunnyFishing
{
    /// <summary>"Tiếp tục" khi thua (GAME_DESIGN luật 12): thêm một ô đợi cá (tối đa FishQueue.MaxSlots).
    /// Không nằm trên khay: Wallet trả xu rồi gọi qua LevelSession.UseSpecial.</summary>
    public class ReviveBooster : Booster
    {
        public override bool NeedsTarget => false;

        public override bool HasTarget() => Ctx != null && Ctx.Queue.SlotCount < FishQueue.MaxSlots;

        public override bool IsTarget(Component tapped, Vector2Int cell) => true;

        public override void Apply(Component tapped, Vector2Int cell) => Ctx.Queue.TryAddSlot();
    }
}
