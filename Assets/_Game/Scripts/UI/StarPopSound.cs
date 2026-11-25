using UnityEngine;
using UnityEngine.UI;

namespace SunnyFishing
{
    /// <summary>Cùng GameObject với Animator AC_WinStars: Animation Event Pop(i) của A_UI_WinStars_Pop lúc sao i bật.
    /// Chỉ kêu với sao đã đạt (sprite = sao sáng); sao sau cao hơn theo hợp âm trưởng (Đô – Mi – Sol).</summary>
    public class StarPopSound : MonoBehaviour
    {
        private static readonly int[] Steps = { 0, 4, 7 };

        [Tooltip("Tiếng một sao (RandomSound, PlayStep theo bán cung).")]
        [SerializeField] private RandomSound _sound;

        [Tooltip("Ảnh 3 sao theo thứ tự (như WinView._stars).")]
        [SerializeField] private Image[] _stars = new Image[3];

        [Tooltip("Sprite sao đã đạt (như WinView._starOn).")]
        [SerializeField] private Sprite _starOn;

        /// <summary>Animation Event: sao `index` vừa bật.</summary>
        public void Pop(int index)
        {
            if (_sound == null || index < 0 || index >= _stars.Length || _stars[index] == null) return;
            if (_stars[index].sprite != _starOn) return;
            _sound.PlayStep(Steps[Mathf.Min(index, Steps.Length - 1)]);
        }
    }
}
