using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Co RectTransform (kéo giãn toàn màn) vào vùng an toàn của máy (tai thỏ, thanh điều hướng). Nền phủ kín đặt ngoài.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _applied;
        private Vector2Int _screen;

        private void Awake() => _rect = (RectTransform)transform;

        private void OnEnable() => Apply();

        // Canvas đổi cỡ (xoay máy, đổi độ phân giải Game view) thì RectTransform con nhận callback này.
        private void OnRectTransformDimensionsChange() => Apply();

        private void Apply()
        {
            if (_rect == null) return;
            var area = Screen.safeArea;
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (area == _applied && screen == _screen) return;
            if (screen.x <= 0 || screen.y <= 0) return;
            _applied = area;
            _screen = screen;
            _rect.anchorMin = new Vector2(area.xMin / screen.x, area.yMin / screen.y);
            _rect.anchorMax = new Vector2(area.xMax / screen.x, area.yMax / screen.y);
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
