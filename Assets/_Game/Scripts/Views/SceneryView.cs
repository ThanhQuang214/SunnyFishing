using UnityEngine;

namespace SunnyFishing
{
    /// <summary>
    /// Bối cảnh bờ trên / dưới theo bộ SceneryTheme của màn đang chơi. Mỗi lần CameraFit canh xong:
    /// đặt mép bờ trên sát trên đỉnh tàu, mép bờ dưới sát dưới khung (theo khung nhìn), trải hết bề ngang màn hình.
    /// Sprite nằm phẳng trên mặt nước (con Top/Bottom xoay X 90°) và được kéo dài theo góc nghiêng camera
    /// nên hiện đúng như ảnh vẽ; tàu, cá đứng trên mặt nước tự che lên bờ.
    /// </summary>
    public class SceneryView : MonoBehaviour
    {
        [Tooltip("Camera canh khung (Cameras/Main Camera).")]
        [SerializeField] private CameraFit _cameraFit;

        [Tooltip("Đọc LevelData của màn đang chơi.")]
        [SerializeField] private LevelSession _session;

        [Tooltip("Bộ dùng khi màn không chọn bộ nào.")]
        [SerializeField] private SceneryTheme _default;

        [Tooltip("Bờ xa phía trên tàu (nằm phẳng, xoay X 90°).")]
        [SerializeField] private SpriteRenderer _top;

        [Tooltip("Bờ gần phía dưới khung (nằm phẳng, xoay X 90°).")]
        [SerializeField] private SpriteRenderer _bottom;

        [Tooltip("Con của Top: dải màu trải tiếp lên trên mép trên ảnh (sprite trắng 1×1 m, pivot đáy).")]
        [SerializeField] private SpriteRenderer _topFill;

        [Tooltip("Con của Bottom: dải màu trải tiếp xuống dưới mép dưới ảnh.")]
        [SerializeField] private SpriteRenderer _bottomFill;

        [Tooltip("Chiều dài dải màu trải tiếp, tính theo chiều cao ảnh (đủ phủ tới mép màn hình máy dài).")]
        [SerializeField, Min(0f)] private float _fillLength = 2f;

        [Tooltip("Mép bờ trên cách đỉnh hộp bao tàu (m theo khung nhìn). Âm = kéo xuống: hộp bao mesh tàu nhô cao hơn phần nhìn thấy ~1 m; tàu tự che bờ.")]
        [SerializeField] private float _topGap = -1f;

        [Tooltip("Mép bờ dưới cách đáy khung + đồ trang trí (m theo khung nhìn).")]
        [SerializeField] private float _bottomGap = 0.3f;

        [Tooltip("Trải rộng hơn màn hình một chút để mép ảnh không lộ.")]
        [SerializeField, Min(1f)] private float _overscan = 1.04f;

        [Tooltip("Độ cao trên mặt nước (m) — trên nước, dưới cá và tàu.")]
        [SerializeField] private float _height = 0.01f;

        private Camera _camera;

        private void Awake()
        {
            if (_cameraFit == null) { Debug.LogError("SceneryView: thiếu CameraFit.", this); return; }
            _camera = _cameraFit.GetComponent<Camera>();
            _cameraFit.Fitted += OnFitted;
        }

        private void OnDestroy()
        {
            if (_cameraFit != null) _cameraFit.Fitted -= OnFitted;
        }

        private void OnFitted(Vector2 min, Vector2 max)
        {
            var level = _session != null ? _session.Level : null;
            var theme = level != null && level.Scenery != null ? level.Scenery : _default;
            Place(_top, theme != null ? theme.Top : null, max.y + _topGap);
            Place(_bottom, theme != null ? theme.Bottom : null, min.y - _bottomGap);
            Fill(_topFill, _top, theme != null ? theme.TopFill : Color.clear, true);
            Fill(_bottomFill, _bottom, theme != null ? theme.BottomFill : Color.clear, false);
        }

        // Dải màu nối tiếp mép xa của ảnh (toạ độ local của sprite cha); chồng 1% vào ảnh để không lộ khe.
        private void Fill(SpriteRenderer fill, SpriteRenderer strip, Color color, bool up)
        {
            if (fill == null || strip == null) return;
            fill.enabled = strip.enabled;
            if (!strip.enabled) return;
            var b = strip.sprite.bounds;
            float overlap = b.size.y * 0.01f;
            fill.color = color;
            fill.transform.localPosition = new Vector3(0f, up ? b.max.y - overlap : b.min.y + overlap, 0f);
            fill.transform.localScale = new Vector3(b.size.x, b.size.y * _fillLength * (up ? 1f : -1f), 1f);
        }

        // viewY: toạ độ dọc theo trục camera (chỉ xoay) của mép bờ.
        private void Place(SpriteRenderer target, Sprite sprite, float viewY)
        {
            if (target == null) return;
            target.enabled = sprite != null;
            if (sprite == null) return;
            target.sprite = sprite;
            var cam = _camera.transform;
            float viewX = (Quaternion.Inverse(cam.rotation) * cam.position).x;
            var p = cam.rotation * new Vector3(viewX, viewY, 0f);
            var f = cam.forward;
            target.transform.position = p + f * ((_height - p.y) / f.y);
            float scale = 2f * _camera.orthographicSize * _camera.aspect * _overscan / sprite.bounds.size.x;
            // Mặt phẳng nước hiện ngắn lại theo |forward.y| (= sin góc nghiêng) → kéo dài bù lại.
            target.transform.localScale = new Vector3(scale, scale / Mathf.Abs(f.y), 1f);
        }
    }
}
