using System.Collections;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Nhịp zoom ngắn (camera trực giao chụm vào rồi nhả) thay cho rung màn hình: có lực mà không làm mỏi mắt.
    /// Gọi Punch(độ mạnh) từ GameEventListener (xô đầy, vật cản vỡ). Mở màn gọi Cancel để không ghi đè cỡ CameraFit vừa đặt.</summary>
    public class CameraPunch : MonoBehaviour
    {
        [SerializeField] private Camera _camera;

        [Tooltip("Bật InstantMode (test) → không zoom.")]
        [SerializeField] private GameConfig _config;

        [Tooltip("Tỉ lệ thu nhỏ orthographicSize ứng với độ mạnh 1 (0.025 = chụm vào 2.5%).")]
        [SerializeField, Range(0f, 0.1f)] private float _amount = 0.025f;

        [Tooltip("Thời gian cả nhịp (giây).")]
        [SerializeField, Min(0.05f)] private float _duration = 0.32f;

        [Tooltip("Dáng nhịp theo thời gian 0..1: 0 = cỡ gốc, 1 = chụm nhất.")]
        [SerializeField] private AnimationCurve _shape = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.18f, 1f), new Keyframe(1f, 0f));

        private float _baseSize;
        private float _strength;
        private Coroutine _run;

        private void OnDisable() => Restore();

        /// <summary>Zoom nhịp với độ mạnh `strength` (1 = xô đầy). Nhịp mới không yếu hơn nhịp đang chạy.</summary>
        public void Punch(float strength)
        {
            if ((_config != null && _config.InstantMode) || !isActiveAndEnabled || _camera == null || strength <= 0f) return;
            if (_run == null) _baseSize = _camera.orthographicSize;
            else StopCoroutine(_run);
            _strength = Mathf.Max(strength, _run != null ? _strength : 0f);
            _run = StartCoroutine(Run());
        }

        /// <summary>Mở màn: dừng nhịp, không trả cỡ cũ (CameraFit đặt cỡ mới).</summary>
        public void Cancel()
        {
            if (_run != null) StopCoroutine(_run);
            _run = null;
            _strength = 0f;
        }

        private IEnumerator Run()
        {
            for (float t = 0f; t < _duration; t += Time.deltaTime)
            {
                _camera.orthographicSize = _baseSize * (1f - _amount * _strength * _shape.Evaluate(t / _duration));
                yield return null;
            }
            Restore();
        }

        private void Restore()
        {
            if (_run != null && _camera != null) _camera.orthographicSize = _baseSize;
            if (_run != null) StopCoroutine(_run);
            _run = null;
            _strength = 0f;
        }
    }
}
