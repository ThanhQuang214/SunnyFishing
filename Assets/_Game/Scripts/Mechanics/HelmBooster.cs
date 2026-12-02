using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Bánh lái: bấm nút → hiện hai mũi tên phía trên → chạm một mũi tên (HelmTurn) → hải lưu xoay một nấc
    /// theo chiều đã chọn; không tính lượt, bộ đếm lượt xoay của màn giữ nguyên.</summary>
    public class HelmBooster : Booster
    {
        public override bool HasTarget() => Ctx != null;

        public override bool IsTarget(Component tapped, Vector2Int cell) => tapped != null && tapped.TryGetComponent(out HelmTurn _);

        public override void Apply(Component tapped, Vector2Int cell) =>
            Ctx.Current.RotateNow(tapped.GetComponent<HelmTurn>().Clockwise);
    }
}
