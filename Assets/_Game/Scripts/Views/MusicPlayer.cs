using System.Collections;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Nhạc nền: mỗi màn một bài (theo số màn, xoay vòng), chơi lại cùng màn thì giữ bài đang phát;
    /// popup Chọn màn → bài Menu. Chuyển bài = mờ chéo giữa hai AudioSource (thời gian thật, vẫn chạy khi game dừng).
    /// Gọi PlayLevel từ EV_LevelStarted, PlayMenu / PlayLevel từ PanelView Shown / Hidden.</summary>
    public class MusicPlayer : MonoBehaviour
    {
        [Tooltip("Hai nguồn (loop, nhóm Music) để mờ chéo.")]
        [SerializeField] private AudioSource _sourceA;
        [SerializeField] private AudioSource _sourceB;

        [SerializeField] private AudioClip _menuTrack;

        [Tooltip("Bài trong màn: màn i dùng bài i % số bài.")]
        [SerializeField] private AudioClip[] _levelTracks;

        [SerializeField, Range(0f, 1f)] private float _volume = 0.5f;

        [Tooltip("Thời gian mờ chéo (giây).")]
        [SerializeField, Min(0f)] private float _fade = 1.2f;

        private LevelSession _session;
        private AudioSource _current;
        private Coroutine _run;

        private void Awake() => _session = GetComponentInParent<LevelSession>();

        public void PlayLevel()
        {
            if (_session == null || _levelTracks == null || _levelTracks.Length == 0) return;
            Play(_levelTracks[Mathf.Max(_session.LevelIndex, 0) % _levelTracks.Length]);
        }

        public void PlayMenu() => Play(_menuTrack);

        private void Play(AudioClip clip)
        {
            if (clip == null || _sourceA == null || _sourceB == null) return;
            if (_current != null && _current.clip == clip && _current.isPlaying) return;
            var next = _current == _sourceA ? _sourceB : _sourceA;
            next.clip = clip;
            next.volume = 0f;
            next.Play();
            if (_run != null) StopCoroutine(_run);
            _run = StartCoroutine(Crossfade(_current, next));
            _current = next;
        }

        private IEnumerator Crossfade(AudioSource from, AudioSource to)
        {
            float start = from != null ? from.volume : 0f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(_fade, 1e-4f))
            {
                to.volume = _volume * t;
                if (from != null) from.volume = start * (1f - t);
                yield return null;
            }
            to.volume = _volume;
            if (from != null) from.Stop();
            _run = null;
        }
    }
}
