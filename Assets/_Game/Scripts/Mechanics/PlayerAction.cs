using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Một nước đi cụ thể: hành động nào, chạm vào đâu, từ đâu (giỏ đang chọn).</summary>
    public readonly struct Move
    {
        public readonly PlayerAction Action;
        public readonly Component Target;
        public readonly Component Source;

        public Move(PlayerAction action, Component target, Component source = null)
        {
            Action = action;
            Target = target;
            Source = source;
        }
    }

    /// <summary>Lớp cha hành động của người chơi. LevelSession, HintFinder và bot chỉ gọi các hàm này.</summary>
    public abstract class PlayerAction : MonoBehaviour
    {
        protected LevelContext Ctx { get; private set; }

        /// <summary>Gọi khi sinh màn.</summary>
        public virtual void Init(LevelContext ctx) => Ctx = ctx;

        /// <summary>Thêm mọi nước đi hợp lệ lúc này. Gọi khi gợi ý, kiểm thua, bot test.</summary>
        public abstract void CollectMoves(List<Move> moves);

        /// <summary>Thêm các nước khác cùng loại với `move` mà bot nên thử (chạm chỗ khác trong đàn khi xô thiếu chỗ).
        /// Mặc định không có. Chỉ bot gọi (HintFinder.CollectBotMoves) — kiểm thua không cần, giữ nhanh.</summary>
        public virtual void CollectVariants(Move move, List<Move> into) { }

        /// <summary>Dựng nước đi từ một lần chạm (`selected` = thứ đang chọn, có thể null). Gọi khi người chơi chạm.</summary>
        public abstract bool TryBuild(Component tapped, Component selected, out Move move);

        /// <summary>Lần chạm này chọn một thứ để chạm tiếp (giỏ). Gọi khi chạm không thành nước đi.</summary>
        public virtual bool TrySelect(Component tapped) => false;

        /// <summary>Chạm không thành nước đi và không chọn được gì: báo vật bị chạm để View phản hồi "không được" (cá bị chặn lắc).
        /// Chỉ LevelSession gọi (chạm của người chơi / test); bot không gọi. Mặc định không làm gì.</summary>
        public virtual void Reject(Component tapped) { }

        /// <summary>Thực hiện nước đi (trạng thái đổi ngay).</summary>
        public abstract void Do(Move move);

        /// <summary>Điểm cho gợi ý / bot: cao hơn = nên làm trước.</summary>
        public virtual float Score(Move move) => 0f;

        /// <summary>Nước đi có tạo tiến triển (dùng để kiểm thua). Mặc định có.</summary>
        public virtual bool MakesProgress(Move move) => true;
    }
}
