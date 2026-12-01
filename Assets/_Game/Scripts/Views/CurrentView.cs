using System.Collections;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình hải lưu: dải mũi tên (SG_CurrentArrows) nằm sát mép trong khung phía thoát, chạy ra ngoài;
    /// đặt hướng cho vệt hải lưu trên mặt nước (global _SF_CurrentDir). Xoay hướng → mờ đi, sang mép mới, hiện lại.</summary>
    [RequireComponent(typeof(Current))]
    public class CurrentView : MonoBehaviour
    {
        private static readonly int CurrentDirId = Shader.PropertyToID("_SF_CurrentDir");
        private static readonly int FlowId = Shader.PropertyToID("_Flow");
        private static readonly int LookId = Shader.PropertyToID("_Look");

        [Tooltip("Quad dải mũi tên (con CurrentArrows, material M_CurrentArrows).")]
        [SerializeField] private Renderer _arrows;

        [Tooltip("Thời gian mờ/hiện khi xoay. Bật InstantMode → đổi ngay.")]
        [SerializeField] private GameConfig _config;

        [Tooltip("Phát khi mũi tên sang mép mới lúc xoay hướng (không phát khi mở màn / mô phỏng gợi ý).")]
        [SerializeField] private GameEvent _changedEvent;

        [Header("Hình dải")]
        [Tooltip("Bề ngang dải (m), tính từ mép trong khung vào.")]
        [SerializeField, Min(0.1f)] private float _width = 0.8f;

        [Tooltip("Cách mép trong khung (m).")]
        [SerializeField, Min(0f)] private float _inset = 0.05f;

        [Tooltip("Chừa hai đầu dải gần cột góc (m).")]
        [SerializeField, Min(0f)] private float _endTrim = 0.6f;

        [Tooltip("Khoảng cách giữa hai nhóm mũi tên dọc mép (m).")]
        [SerializeField, Min(0.2f)] private float _groupSpacing = 1f;

        [Tooltip("Dải sáng chạy ra ngoài: vòng/giây.")]
        [SerializeField, Min(0f)] private float _speed = 0.8f;

        [Tooltip("Độ dày nét mũi tên (theo bề ngang dải).")]
        [SerializeField, Range(0.02f, 0.3f)] private float _thickness = 0.13f;

        [Tooltip("Độ dày viền xanh đậm quanh nét (theo bề ngang dải) — để mũi tên nổi trên nước sáng.")]
        [SerializeField, Range(0f, 0.15f)] private float _outline = 0.05f;

        [Tooltip("Độ đậm viền (0 = không viền).")]
        [SerializeField, Range(0f, 1f)] private float _outlineStrength = 0.85f;

        [Tooltip("Độ cao trên mặt nước (m) — dưới cá.")]
        [SerializeField] private float _height = 0.005f;

        [Tooltip("Thời gian mờ đi rồi hiện lại khi xoay (giây, mỗi nửa).")]
        [SerializeField, Min(0f)] private float _fadeTime = 0.25f;

        private Current _current;
        private FrameBuilder _frame;
        private MaterialPropertyBlock _block;
        private Coroutine _swap;
        private ExitDirection _shown;
        private bool _hasDirection;

        private bool Instant => _config == null || _config.InstantMode || !isActiveAndEnabled;

        private void Awake()
        {
            _current = GetComponent<Current>();
            _frame = GetComponentInChildren<FrameBuilder>(true);
            _block = new MaterialPropertyBlock();
            _current.Rotated += OnRotated;
            if (_frame != null) _frame.Built += OnFrameBuilt;
            if (_arrows != null) _arrows.enabled = false;
        }

        private void OnDestroy()
        {
            if (_current != null) _current.Rotated -= OnRotated;
            if (_frame != null) _frame.Built -= OnFrameBuilt;
        }

        private void OnFrameBuilt() => Place(1f);

        private void OnRotated()
        {
            var d = Directions.ToVector(_current.Direction);
            Shader.SetGlobalVector(CurrentDirId, new Vector4(d.x, d.y, 0f, 0f));
            // Lần đầu nhận hướng (Current.Init, trước hoặc sau khi khung dựng) → đặt ngay, không nháy, không phát sự kiện.
            bool first = !_hasDirection;
            _hasDirection = true;
            if (_frame == null || !_frame.IsBuilt || _arrows == null) return;
            if (_swap != null) StopCoroutine(_swap);
            _swap = null;
            if (first || Instant || !_arrows.enabled || _shown == _current.Direction) Place(1f);
            else _swap = StartCoroutine(Swap());
        }

        private IEnumerator Swap()
        {
            yield return Fade(1f, 0f);
            Place(0f);
            if (_changedEvent != null && !_current.EveryTurn) _changedEvent.Raise();
            yield return Fade(0f, 1f);
            _swap = null;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(_fadeTime, 1e-4f))
            {
                SetLook(Mathf.Lerp(from, to, t));
                yield return null;
            }
            SetLook(to);
        }

        /// <summary>Đặt dải ở mép trong khung phía thoát: trục X của quad (UV.x) chỉ ra ngoài, trục Y dọc mép.</summary>
        private void Place(float alpha)
        {
            if (_arrows == null || _frame == null || !_frame.IsBuilt) return;
            _shown = _current.Direction;
            var d = Directions.ToVector(_shown);
            var r = _frame.Area;
            float off = _inset + _width * 0.5f;
            bool horizontal = d.x != 0;
            float length = (horizontal ? r.height : r.width) - _endTrim * 2f;
            var center = horizontal
                ? new Vector3(d.x > 0 ? r.xMax - off : r.xMin + off, _height, r.center.y)
                : new Vector3(r.center.x, _height, d.y > 0 ? r.yMax - off : r.yMin + off);
            var t = _arrows.transform;
            t.localPosition = center;
            t.localRotation = Quaternion.Euler(90f, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 0f);
            t.localScale = new Vector3(_width, Mathf.Max(length, 0.1f), 1f);
            _block.SetVector(FlowId, new Vector4(length / _groupSpacing, _speed, 0f, 0f));
            SetLook(alpha);
            _arrows.enabled = true;
        }

        private void SetLook(float alpha)
        {
            _block.SetVector(LookId, new Vector4(_thickness, alpha, _outline, _outlineStrength));
            _arrows.SetPropertyBlock(_block);
        }
    }
}
