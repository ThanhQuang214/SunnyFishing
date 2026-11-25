using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Lớp cha booster (GAME_DESIGN luật 10). Không phải PlayerAction: bot và bộ kiểm thua không thấy booster.
    /// LevelSession chọn booster, kiểm mục tiêu, chụp hoàn tác rồi gọi Apply.</summary>
    public abstract class Booster : MonoBehaviour
    {
        protected LevelContext Ctx { get; private set; }

        /// <summary>Gọi khi sinh màn.</summary>
        public virtual void Init(LevelContext ctx) => Ctx = ctx;

        /// <summary>Phải chạm mục tiêu sau khi chọn. Sai = dùng ngay khi bấm nút. Hỏi khi chọn booster.</summary>
        public virtual bool NeedsTarget => true;

        /// <summary>Tính là một nước (trừ lượt xoay của màn). Hỏi sau khi dùng.</summary>
        public virtual bool CountsAsTurn => false;

        /// <summary>Lúc này có mục tiêu hợp lệ nào không; không có thì nút tắt. Hỏi khi HUD làm mới và khi chọn.</summary>
        public abstract bool HasTarget();

        /// <summary>Lần chạm này trúng mục tiêu hợp lệ. `cell` = ô trên mặt bàn dưới điểm chạm. Hỏi trước khi chụp hoàn tác.</summary>
        public abstract bool IsTarget(Component tapped, Vector2Int cell);

        /// <summary>Dùng lên mục tiêu đã kiểm. Trạng thái đổi ngay; animation do View của từng vật lo.</summary>
        public abstract void Apply(Component tapped, Vector2Int cell);
    }
}
