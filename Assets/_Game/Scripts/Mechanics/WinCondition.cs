using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Lớp cha điều kiện thắng, gắn trên gốc prefab màn.</summary>
    public abstract class WinCondition : MonoBehaviour
    {
        /// <summary>Đã thắng chưa. Gọi sau mỗi nước.</summary>
        public abstract bool IsMet(LevelContext ctx);
    }
}
