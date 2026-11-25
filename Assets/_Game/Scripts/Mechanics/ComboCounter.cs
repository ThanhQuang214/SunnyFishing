using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Trên PF_Boat: combo = số nước liên tiếp làm đầy ít nhất một xô (giỏ hết cá không tính).
    /// Nước không đầy xô nào → về 0. Nằm trên tàu nên hoàn tác / bot mô phỏng tự trả lại.</summary>
    public class ComboCounter : MonoBehaviour, IUndoable
    {
        /// <summary>Mức combo sau nước vừa đi (1 = nước này đầy xô, nước trước không).</summary>
        public int Level { get; private set; }

        /// <summary>TurnResolver gọi sau mỗi nước, trước khi cất xô đầy (hình xô rời tàu đọc mức mới).</summary>
        public void Record(int filled) => Level = filled > 0 ? Level + 1 : 0;

        public object Save() => Level;

        public void Load(object state) => Level = (int)state;
    }
}
