using UnityEngine;
using UnityEngine.EventSystems;

namespace SunnyFishing
{
    /// <summary>Tấm tối phủ màn của hướng dẫn: chặn chạm (nút HUD, bàn) trừ trong lỗ sáng / trên bàn tay (lọt xuống bàn);
    /// chạm vào chỗ tối → bỏ qua bước tự hết giờ (TutorialGuide.SkipTimed).</summary>
    public class TutorialDim : MonoBehaviour, ICanvasRaycastFilter, IPointerClickHandler
    {
        [SerializeField] private TutorialHandView _view;
        [SerializeField] private TutorialGuide _guide;

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) => !_view.Passes(screenPoint);

        public void OnPointerClick(PointerEventData eventData) => _guide.SkipTimed();
    }
}
