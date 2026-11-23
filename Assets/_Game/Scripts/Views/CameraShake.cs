using System.Collections;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Rung camera ngắn, tắt dần (nhiễu Perlin, mặt phẳng ngang). Đặt ở gốc Cameras (không phải Main Camera)
    /// để không tranh vị trí với CameraFit. Gọi Shake(độ mạnh) từ GameEventListener (xô đầy, vật cản vỡ…).</summary>
    public class CameraShake : MonoBehaviour
    {
        [Tooltip("Bật InstantMode (test) → không rung.")]
        [SerializeField] private GameConfig _config;

        [Tooltip("Biên độ (m) ứng với độ mạnh 1.")]
        [SerializeField, Min(0f)] private float _amplitude = 0.22f;

        [Tooltip("Thời gian rung (giây).")]
        [SerializeField, Min(0.01f)] private float _duration = 0.35f;

        [Tooltip("Tần số nhiễu (lần/giây).")]
        [SerializeField, Min(0f)] private float _frequency = 20f;

        private Vector3 _base;
        private float _strength;
        private Coroutine _run;

        private void Awake() => _base = transform.localPosition;

        private void OnDisable() => Settle();

        /// <summary>Rung với độ mạnh `strength` (1 = xô đầy). Rung mới không yếu hơn rung đang chạy.</summary>
        public void Shake(float strength)
        {
            if ((_config != null && _config.InstantMode) || !isActiveAndEnabled || strength <= 0f) return;
            _strength = Mathf.Max(strength, _run != null ? _strength : 0f);
            if (_run != null) StopCoroutine(_run);
            _run = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            float seed = Random.value * 100f;
            for (float t = 0f; t < _duration; t += Time.deltaTime)
            {
                float k = _strength * _amplitude * (1f - t / _duration);
                float x = Mathf.PerlinNoise(seed, t * _frequency) * 2f - 1f;
                float z = Mathf.PerlinNoise(seed + 37f, t * _frequency) * 2f - 1f;
                transform.localPosition = _base + new Vector3(x, 0f, z) * k;
                yield return null;
            }
            Settle();
        }

        private void Settle()
        {
            if (_run != null) StopCoroutine(_run);
            _run = null;
            _strength = 0f;
            transform.localPosition = _base;
        }
    }
}
