using System.Collections;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Cá bị chạm mà đàn bị chặn (Fish.Blocked): lắc đầu mạnh tại chỗ rồi về hướng cũ, không bơi (GAME_DESIGN luật 2).
    /// Tách khỏi FishView để FishView không quá dài; chỉ xoay Visual quanh hướng hiện tại.</summary>
    public class FishShakeView : MonoBehaviour
    {
        [Tooltip("Gốc hình cá (cùng Visual của FishView).")]
        [SerializeField] private Transform _visual;
        [SerializeField] private GameConfig _config;
        [Tooltip("Thời gian lắc (s).")]
        [SerializeField, Min(0.05f)] private float _time = 0.45f;
        [Tooltip("Góc lắc đầu tối đa (độ), nhỏ dần về 0.")]
        [SerializeField, Range(0f, 60f)] private float _angle = 25f;
        [Tooltip("Số lần lắc qua lại.")]
        [SerializeField, Min(1f)] private float _cycles = 3f;
        [Tooltip("Nghiêng mình theo nhịp lắc (độ).")]
        [SerializeField, Range(0f, 30f)] private float _roll = 10f;

        private Fish _fish;
        private Coroutine _shake;
        private Quaternion _rest;

        private void Awake()
        {
            _fish = GetComponent<Fish>();
            _fish.Blocked += Shake;
        }

        private void OnDestroy()
        {
            if (_fish != null) _fish.Blocked -= Shake;
        }

        // Ẩn giữa chừng (hoàn tác, chơi lại) → trả hướng cũ; FishView.OnEnable cũng đặt lại hướng theo hải lưu.
        private void OnDisable() => Stop();

        private void Shake()
        {
            if (_visual == null || !isActiveAndEnabled || (_config != null && _config.InstantMode)) return;
            Stop();
            _rest = _visual.localRotation;
            _shake = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / _time)
            {
                float wave = Mathf.Sin(t * _cycles * 2f * Mathf.PI) * (1f - t);
                _visual.localRotation = _rest * Quaternion.Euler(0f, _angle * wave, _roll * wave);
                yield return null;
            }
            Stop();
        }

        private void Stop()
        {
            if (_shake == null) return;
            StopCoroutine(_shake);
            _shake = null;
            if (_visual != null) _visual.localRotation = _rest;
        }
    }
}
