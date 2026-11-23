using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Bánh lái: xoay hải lưu một nấc theo chiều kim đồng hồ ngay khi bấm; không tính lượt.</summary>
    public class HelmBooster : Booster
    {
        public override bool NeedsTarget => false;

        public override bool HasTarget() => Ctx != null;

        public override bool IsTarget(Component tapped, Vector2Int cell) => true;

        public override void Apply(Component tapped, Vector2Int cell) => Ctx.Current.RotateNow();
    }
}
