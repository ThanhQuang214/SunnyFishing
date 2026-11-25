using System.Collections;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Phát một clip ngẫu nhiên với pitch ngẫu nhiên qua AudioSource cùng object. Gọi Play từ GameEventListener /
    /// UnityEvent; PlayStep(n) nâng pitch n bán cung (combo cao dần). Nhiều lần gọi trong _minInterval chỉ kêu một lần
    /// (cả đàn cá phát EV_FishTaken cùng khung hình). Nhiều AudioSource trên object → phát xoay vòng, vì đổi pitch
    /// của một nguồn làm méo cả tiếng còn đang vang. _autoInterval > 0 → tự phát lặp lại sau khoảng ngẫu nhiên (hải âu).</summary>
    [RequireComponent(typeof(AudioSource))]
    public class RandomSound : MonoBehaviour
    {
        [Tooltip("Clip chọn ngẫu nhiên mỗi lần phát (SFX_*).")]
        [SerializeField] private AudioClip[] _clips;

        [Tooltip("Khoảng pitch ngẫu nhiên.")]
        [SerializeField] private Vector2 _pitch = new Vector2(0.95f, 1.05f);

        [Tooltip("Âm lượng mỗi lần phát (nhân với AudioSource.volume).")]
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;

        [Tooltip("Gọi lại trong khoảng này (giây) thì bỏ qua.")]
        [SerializeField, Min(0f)] private float _minInterval = 0.05f;

        [Tooltip("PlayStep: số bán cung tối đa (combo rất cao không chói tai).")]
        [SerializeField, Min(0)] private int _maxStep = 7;

        [Tooltip("Tự phát sau mỗi khoảng ngẫu nhiên (giây, min–max); (0, 0) = tắt.")]
        [SerializeField] private Vector2 _autoInterval;

        private AudioSource[] _sources;
        private int _nextSource;
        private float _lastTime = -1f;

        private void Awake() => _sources = GetComponents<AudioSource>();

        private void OnEnable()
        {
            if (_autoInterval.y > 0f) StartCoroutine(AutoPlay());
        }

        private IEnumerator AutoPlay()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(_autoInterval.x, _autoInterval.y));
                Play();
            }
        }

        public void Play() => PlayStep(0);

        /// <summary>Phát cao hơn `step` bán cung.</summary>
        public void PlayStep(int step)
        {
            if (_sources == null || _sources.Length == 0 || _clips == null || _clips.Length == 0) return;
            if (_lastTime >= 0f && Time.unscaledTime - _lastTime < _minInterval) return;
            _lastTime = Time.unscaledTime;
            var clip = _clips[Random.Range(0, _clips.Length)];
            if (clip == null) return;
            float semitones = Mathf.Clamp(step, 0, _maxStep);
            var source = _sources[_nextSource];
            _nextSource = (_nextSource + 1) % _sources.Length;
            source.pitch = Random.Range(_pitch.x, _pitch.y) * Mathf.Pow(2f, semitones / 12f);
            source.PlayOneShot(clip, _volume);
        }
    }
}
