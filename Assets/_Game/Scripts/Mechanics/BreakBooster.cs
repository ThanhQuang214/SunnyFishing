using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Phá vật cản: chạm một thùng, khối băng hoặc thanh đá → vỡ ngay (cả đá). Không tính lượt.</summary>
    public class BreakBooster : Booster
    {
        public override bool HasTarget()
        {
            if (Ctx == null) return false;
            foreach (var item in Ctx.Board.Items)
                if (item.OnBoard && item is Obstacle) return true;
            return false;
        }

        public override bool IsTarget(Component tapped, Vector2Int cell) => Find(tapped, cell) != null;

        public override void Apply(Component tapped, Vector2Int cell) => Find(tapped, cell).ForceBreak();

        // Vật cản không có collider: tìm theo ô dưới điểm chạm (chạm cá dưới băng cũng ra băng).
        private Obstacle Find(Component tapped, Vector2Int cell)
        {
            var hit = tapped != null ? tapped.GetComponentInParent<Obstacle>() : null;
            if (hit != null && hit.OnBoard) return hit;
            foreach (var item in Ctx.Board.ItemsAt(cell))
                if (item.OnBoard && item is Obstacle o) return o;
            return null;
        }
    }
}
