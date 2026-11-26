using System.Collections;
using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Chữ "+50" / "−1" bật ra cạnh số xu/mạng rồi trôi về số và mờ dần (thời gian thật: popup dừng game vẫn chạy).
    /// WalletBarView gọi Play khi số đổi. Object luôn bật; ẩn bằng alpha 0.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class DeltaPopup : MonoBehaviour
    {
        [Tooltip("Tổng thời gian (giây).")]
        [SerializeField, Min(0.1f)] private float _duration = 1.3f;
        [Tooltip("Quãng trôi (px) từ chỗ bật ra về phía số.")]
        [SerializeField] private Vector2 _travel = new Vector2(0f, 34f);
        [SerializeField, Min(1f)] private float _popScale = 1.35f;

        private TMP_Text _text;
        private RectTransform _rt;
        private Vector2 _home;
        private Coroutine _play;

        private void Awake()
        {
            _text = GetComponent<TMP_Text>();
            _rt = (RectTransform)transform;
            _home = _rt.anchoredPosition;
            _text.alpha = 0f;
        }

        public void Play(string text, Color color)
        {
            if (_text == null) Awake();
            _text.text = text;
            _text.color = color;
            if (_play != null) StopCoroutine(_play);
            if (isActiveAndEnabled) _play = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            // Kẹp bước thời gian: khung hình khựng lúc thắng (hạt, timeline) không được nuốt mất nhịp bật chữ.
            for (float t = 0f; t < _duration; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                Apply(t / _duration);
                yield return null;
            }
            Apply(1f);
            _play = null;
        }

        // 0–0.15 phồng to rồi về cỡ thường, giữ tới 0.6, sau đó trôi về số và mờ.
        private void Apply(float k)
        {
            float pop = k < 0.15f ? Mathf.Lerp(0.4f, _popScale, k / 0.15f) : Mathf.Lerp(_popScale, 1f, Mathf.Clamp01((k - 0.15f) / 0.15f));
            float fade = Mathf.Clamp01((k - 0.6f) / 0.4f);
            transform.localScale = Vector3.one * pop;
            _rt.anchoredPosition = _home + _travel * fade;
            _text.alpha = 1f - fade;
        }

        private void OnDisable()
        {
            _play = null;
            if (_text != null) _text.alpha = 0f;
        }
    }
}
